using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// Karantina Sokagi atmosfer detaylari: kum torbasi siperleri, cesetler ve kan, Turkce uyari tabelalari / afisler,
// dikkat seridi, grafitiler, kursun delikleri, yanmis arac + duman, dukkan tabelalari ve tenteler, gece icerden yanan
// birkac pencere, kavsak koselerinde pilastirlar (cati tacindaki kesikleri kapatir). Dokular Python ile uretildi
// (_Yedek_KarantinaSokagi/Arac_Python/doku_uret.py), fontlar OFL/Apache lisansli.
public static partial class KarantinaSahne
{
    const string AtmDoku = UretilenDoku + "/Atmosfer";
    const string AtmMat = UretilenMat + "/Atmosfer";
    static Material mCuval, mCamKirik, mCamAydinlik, mSerit, mAfis, mKarton, mYanik, mKoseTasi, mDirek;
    static Material[] mKan, mGrafiti, mDukkan, mTente, mPencereIsik;
    static Material mKursun;
    static readonly Dictionary<string, Material> mTabela = new Dictionary<string, Material>();
    static readonly Dictionary<Dictionary<Material, Material>, Dictionary<Material, Material>> kirikDeg = new Dictionary<Dictionary<Material, Material>, Dictionary<Material, Material>>();

    static string AD(string dosya) => AtmDoku + "/" + dosya;

    static Material Dekal(string ad, string doku, float puruz, int sira)
    {
        var m = KarantinaKurulum.Malzeme(AtmMat + "/" + ad + ".mat", AD(doku), null, null, "BLEND", 0.5f, false, Color.white, 0f, puruz);
        m.SetFloat("_BlendModePreserveSpecular", 0f);   // saydam kisimda beyaz dikdortgen olmasin (bkz. mLeke)
        BaseShaderGUI.SetMaterialKeywords(m, UnityEditor.Rendering.Universal.ShaderGUI.LitGUI.SetMaterialKeywords);
        m.renderQueue = sira;
        EditorUtility.SetDirty(m);
        return m;
    }

    static void AtmosferMalzemeleri()
    {
        KarantinaKurulum.Klasor(AtmMat);
        kirikDeg.Clear();
        mCuval = KarantinaKurulum.Malzeme(AtmMat + "/Cuval.mat", AD("cuval_renk.png"), AD("cuval_nor_gl.png"), null, "OPAQUE", 0.5f, false, Color.white, 0f, 0.92f);
        mCamKirik = KarantinaKurulum.Malzeme(AtmMat + "/Cam_Kirik.mat", AD("cam_kirik_rgba.png"), null, null, "BLEND", 0.5f, true, Color.white, 0f, 0.18f);
        mCamAydinlik = KarantinaKurulum.Malzeme(AtmMat + "/Cam_Aydinlik.mat", null, null, null, "BLEND", 0.5f, true, new Color(0.16f, 0.15f, 0.13f, 0.32f), 0f, 0.15f);
        mSerit = KarantinaKurulum.Malzeme(AtmMat + "/Dikkat_Seridi.mat", AD("serit_dikkat.png"), null, null, "OPAQUE", 0.5f, true, Color.white, 0f, 0.55f);
        mAfis = KarantinaKurulum.Malzeme(AtmMat + "/Afis_Salgin.mat", AD("afis_salgin_rgba.png"), null, null, "MASK", 0.5f, false, Color.white, 0f, 0.85f);
        mKarton = KarantinaKurulum.Malzeme(AtmMat + "/Karton_Yardim.mat", AD("karton_yardim.png"), null, null, "OPAQUE", 0.5f, false, Color.white, 0f, 0.95f);
        mYanik = KarantinaKurulum.Malzeme(AtmMat + "/Yanik.mat", null, D("moloz_yama_nor_gl.jpg"), null, "OPAQUE", 0.5f, false, new Color(0.045f, 0.04f, 0.036f), 0.15f, 0.9f);
        mKoseTasi = mBeton;
        mDirek = KarantinaKurulum.Malzeme(AtmMat + "/Direk_Metal.mat", null, null, null, "OPAQUE", 0.5f, false, new Color(0.22f, 0.22f, 0.21f), 0.8f, 0.55f);
        foreach (var t in new[] { "tabela_karantina", "tabela_enfeksiyon", "tabela_dur", "tabela_tahliye" })
            mTabela[t] = KarantinaKurulum.Malzeme(AtmMat + "/" + t + ".mat", AD(t + ".png"), null, null, "OPAQUE", 0.5f, false, Color.white, 0.25f, 0.55f);
        mKan = Enumerable.Range(1, 6).Select(i => Dekal("Kan_" + i, "kan_" + i + "_rgba.png", i <= 2 ? 0.25f : 0.5f, 3002)).ToArray();
        mGrafiti = Enumerable.Range(1, 6).Select(i => Dekal("Grafiti_" + i, "grafiti_" + i + "_rgba.png", 0.6f, 3003)).ToArray();
        mKursun = Dekal("Kursun_Delikleri", "kursun_delikleri_rgba.png", 0.85f, 3003);
        mDukkan = Enumerable.Range(1, 10).Select(i => KarantinaKurulum.Malzeme(AtmMat + "/Dukkan_" + i + ".mat", AD("dukkan_" + i + ".png"), null, null, "OPAQUE", 0.5f, false, Color.white, 0.1f, 0.7f)).ToArray();
        mTente = Enumerable.Range(1, 3).Select(i => KarantinaKurulum.Malzeme(AtmMat + "/Tente_" + i + ".mat", AD("tente_" + i + ".png"), null, null, "OPAQUE", 0.5f, true, Color.white, 0f, 0.9f)).ToArray();
        mPencereIsik = Enumerable.Range(1, 3).Select(i =>
        {
            var m = KarantinaKurulum.Malzeme(AtmMat + "/Pencere_Isik_" + i + ".mat", null, null, null, "OPAQUE", 0.5f, false, new Color(0.02f, 0.015f, 0.01f), 0f, 0.9f);
            m.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(AD("pencere_isik_" + i + ".png")));
            m.SetColor("_EmissionColor", new Color(0.004f, 0.003f, 0.002f));   // SokakLambasi gece acar
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            BaseShaderGUI.SetMaterialKeywords(m, UnityEditor.Rendering.Universal.ShaderGUI.LitGUI.SetMaterialKeywords);
            m.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(m);
            return m;
        }).ToArray();
    }

    // Binanin cam degisim tablosunun kirik camli kopyasi (UstModul pencerelerin bir kismina verir).
    static Dictionary<Material, Material> KirikCamli(Dictionary<Material, Material> deg)
    {
        if (kirikDeg.TryGetValue(deg, out var k)) return k;
        k = deg.ToDictionary(e => e.Key, e => e.Value == mCam ? mCamKirik : e.Value);
        kirikDeg[deg] = k;
        return k;
    }

    // Duvara yapisik (normal yonune bakan) dik karo: grafiti, afis, kursun delikleri. Dokunun ustu dunyada yukari.
    static GameObject DuvarKarosu(string ad, Vector3 merkez, Vector3 n, Vector2 boyut, Material m, Transform ebeveyn, float aci = 0f, bool golge = false)
    {
        var go = new GameObject(ad);
        go.transform.SetParent(ebeveyn, false);
        go.transform.position = merkez + n * 0.012f;
        // dokunun "yukari"si: dunya yukarisinin yuzey duzlemindeki izdusumu (egimli bariyer yuzunde de dogru durur)
        Vector3 ust = Vector3.ProjectOnPlane(Vector3.up, n);
        if (ust.sqrMagnitude < 1e-4f) ust = Vector3.forward;
        go.transform.rotation = Quaternion.AngleAxis(aci, n) * Quaternion.LookRotation(ust.normalized, n);
        go.transform.localScale = new Vector3(boyut.x, 1f, boyut.y);
        go.AddComponent<MeshFilter>().sharedMesh = Duzlem();
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = m;
        mr.shadowCastingMode = golge ? ShadowCastingMode.On : ShadowCastingMode.Off;
        Statik(go);
        return go;
    }

    static void Atmosfer()
    {
        var grp = Alt("Atmosfer", cevre);
        KumTorbalari(Alt("KumTorbalari", grp));
        Cesetler(Alt("Cesetler", grp));
        YanmisArac(Alt("YanmisArac", grp));
        Tabelalar(Alt("Tabelalar", grp));
        Seritler(Alt("DikkatSeritleri", grp));
        Grafitiler(Alt("Grafiti_Afis", grp));
        KursunDelikleri(Alt("KursunDelikleri", grp));
        DukkanTabelalari(Alt("Dukkanlar", grp));
        YananPencereler(Alt("YananPencereler", grp));
        KoseDolgulari(Alt("KosePilastirlari", grp));
    }

    // ================================================================ kum torbalari
    static Mesh torbaMesh;

    // Yuvarlatilmis, ortasi hafif cokuk yastik: alt bolunmus kup -> yuvarlak koseli kutu -> olcek.
    static Mesh TorbaMesh()
    {
        if (torbaMesh != null) return torbaMesh;
        const int N = 6;
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        Vector3[] yuzN = { Vector3.up, Vector3.down, Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
        foreach (var n in yuzN)
        {
            Vector3 a = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.up;
            Vector3 b = Vector3.Cross(n, a);
            int bas = v.Count;
            for (int i = 0; i <= N; i++)
                for (int j = 0; j <= N; j++)
                {
                    float s = i / (float)N * 2f - 1f, t = j / (float)N * 2f - 1f;
                    Vector3 p = n + a * s + b * t;
                    const float r = 0.55f;   // kose yaricapi (birim kupte)
                    Vector3 c = new Vector3(Mathf.Clamp(p.x, -1 + r, 1 - r), Mathf.Clamp(p.y, -1 + r, 1 - r), Mathf.Clamp(p.z, -1 + r, 1 - r));
                    Vector3 d = p - c;
                    if (d.sqrMagnitude > 1e-6f) p = c + d.normalized * r;
                    p = Vector3.Scale(p, new Vector3(0.31f, 0.085f, 0.18f));
                    p.y -= 0.016f * (1f - p.x * p.x / 0.096f) * (1f - p.z * p.z / 0.032f) * (p.y > 0 ? 1f : 0.3f);   // ust ortasi cokuk
                    v.Add(p);
                    uv.Add(new Vector2((s + 1) * 0.9f, (t + 1) * 0.55f));
                }
            for (int i = 0; i < N; i++)
                for (int j = 0; j < N; j++)
                {
                    int k = bas + i * (N + 1) + j;
                    tri.AddRange(new[] { k, k + 1, k + N + 2, k, k + N + 2, k + N + 1 });
                }
        }
        var m = new Mesh { name = "KumTorbasi" };
        m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
        // yuz yonu: dis normal ile tutarli olsun
        m.RecalculateNormals();
        var nr = m.normals; bool ters = false;
        for (int i = 0; i < v.Count; i += 37) if (Vector3.Dot(nr[i], v[i]) < 0) { ters = true; break; }
        if (ters) { for (int i = 0; i < tri.Count; i += 3) { int x = tri[i + 1]; tri[i + 1] = tri[i + 2]; tri[i + 2] = x; } m.SetTriangles(tri, 0); m.RecalculateNormals(); }
        m.RecalculateTangents(); m.RecalculateBounds();
        string yol = KarantinaKurulum.ModelKlasor + "/Uretilen/KumTorbasi.asset";
        KarantinaKurulum.Klasor(KarantinaKurulum.ModelKlasor + "/Uretilen");
        AssetDatabase.DeleteAsset(yol);
        AssetDatabase.CreateAsset(m, yol);
        torbaMesh = m;
        return m;
    }

    // a'dan b'ye kum torbasi duvari: sira sira (tugla gibi kaydirmali), iki torba kalinliginda; tek mesh + tek carpistirici.
    static void Siper(string ad, Vector3 a, Vector3 b, int sira, Transform grp)
    {
        var torba = TorbaMesh();
        Vector3 d = b - a; d.y = 0f;
        float L = d.magnitude; d /= L;
        Vector3 yan = Vector3.Cross(Vector3.up, d);
        var kok = new GameObject(ad);
        kok.transform.SetParent(grp, false);
        kok.transform.position = new Vector3(a.x, a.y, a.z);
        kok.transform.rotation = Quaternion.LookRotation(yan, Vector3.up);   // yerel x = -d ... asagida dunya uzayinda hesaplaniyor
        var parcalar = new List<CombineInstance>();
        const float boy = 0.62f, yukseklik = 0.15f, kalinlik = 0.36f;
        for (int s = 0; s < sira; s++)
        {
            int derinlik = s < sira - 1 ? 2 : 1;           // en ust sira tek torba
            for (int k = 0; k < derinlik; k++)
            {
                float kay = (s % 2) * boy * 0.5f;
                for (float x = kay; x < L - boy * 0.4f; x += boy * R(0.94f, 1.0f))
                {
                    Vector3 p = a + d * (x + boy * 0.5f) + yan * ((k - (derinlik - 1) * 0.5f) * kalinlik + R(-0.03f, 0.03f));
                    p.y = a.y + 0.075f + s * yukseklik;
                    // torbanin uzun ekseni (yerel x) duvar boyunca
                    var donus = Quaternion.LookRotation(yan, Vector3.up) * Quaternion.Euler(R(-3f, 3f), R(-7f, 7f), R(-4f, 4f));
                    var olcek = new Vector3(R(0.92f, 1.06f), R(0.9f, 1.1f), R(0.92f, 1.05f));
                    parcalar.Add(new CombineInstance { mesh = torba, transform = kok.transform.worldToLocalMatrix * Matrix4x4.TRS(p, donus, olcek) });
                }
            }
        }
        var m = new Mesh { name = ad, indexFormat = IndexFormat.UInt32 };
        m.CombineMeshes(parcalar.ToArray(), true, true);
        m.RecalculateBounds();
        string yol = KarantinaKurulum.ModelKlasor + "/Uretilen/" + ad + ".asset";
        AssetDatabase.DeleteAsset(yol);
        AssetDatabase.CreateAsset(m, yol);
        kok.AddComponent<MeshFilter>().sharedMesh = m;
        kok.AddComponent<MeshRenderer>().sharedMaterial = mCuval;
        var bc = kok.AddComponent<BoxCollider>();
        bc.center = m.bounds.center; bc.size = m.bounds.size;
        Statik(kok);
        Yurunmez(kok);
        kok.AddComponent<YuzeySesi>().tur = YuzeySesi.Tur.Karton;   // kumla dolu cuval: tok, boguk isabet
    }

    static void KumTorbalari(Transform grp)
    {
        // kontrol noktasinin iki kanadi (kaldirimlarda, zombilerin gectigi bariyer gecitlerinin disinda)
        Siper("Siper_Bati", Z(-8.7f, -43.0f) , Z(-5.5f, -44.9f), 4, grp);
        Siper("Siper_Dogu", Z(5.5f, -44.9f), Z(8.7f, -43.0f), 4, grp);
        // oyuncunun arkasi: ortasi acik alcak siper (varil atesine gecis)
        Siper("Siper_Arka_Bati", Z(-4.2f, -55.8f), Z(-1.3f, -56.2f), 3, grp);
        Siper("Siper_Arka_Dogu", Z(1.3f, -56.2f), Z(4.2f, -55.8f), 3, grp);
        // jeneratorlerin yanlarina alcak koruma (zombi yolunu kesmeden)
        Siper("Siper_JenBati", Z(-5.6f, -48.6f), Z(-4.8f, -50.6f), 3, grp);
        Siper("Siper_JenDogu", Z(4.8f, -50.6f), Z(5.6f, -48.6f), 3, grp);
        L("Kum torbasi siperleri: 6");
    }

    // ================================================================ cesetler ve kan
    static void Cesetler(Transform grp)
    {
        var liste = new (string pf, Vector3 p, float yaw)[]
        {
            ("Warzombie F Pedroso", Z(-4.9f, -38.4f), 200f),     // bariyerin onunde vurulmus
            ("copzombie_l_actisdato", Z(4.6f, -37.0f), 150f),
            ("Zombiegirl W Kurniawan", Z(-7.3f, -26.5f), 80f),   // kaldirimda
            ("Girlscout T Masuyama", Z(2.2f, -12.5f), 310f),     // caddede
            ("copzombie_l_actisdato", Z(3.0f, 39.0f), 20f),      // yanmis aracin yaninda
            ("Warzombie F Pedroso", Z(-27.5f, 40.5f), 95f),      // ara sokak
            ("Zombiegirl W Kurniawan", Z(-0.8f, 79.2f), 175f),   // kuzey barikati
        };
        int i = 0;
        foreach (var (pf, p, yaw) in liste)
        {
            var c = CesetYap(pf, "Ceset_" + (++i), grp);
            if (c == null) continue;
            c.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, yaw, 0f));
            L(c.name + " zemine oturtuldu: " + CesetiZemineOturt(c));
            // altina kan golu ve etrafina sicrama: cesedin SON yerine gore (duz yer aramasi onu 2 m'ye kadar kaydirabilir)
            var rs = c.GetComponentsInChildren<Renderer>();
            Bounds gb = rs[0].bounds;
            foreach (var r in rs) gb.Encapsulate(r.bounds);
            Vector3 orta = new Vector3(gb.center.x, 0f, gb.center.z);
            orta.y = CesetZemini(orta);
            Karo("Kan_Golu", orta + new Vector3(0f, 0.013f, 0f),
                 new Vector2(R(1.6f, 2.3f), R(1.4f, 2.0f)), R(0, 360), mKan[i % 2], grp);
            if (Sans(0.6f))
            {
                Vector3 s = orta + new Vector3(R(-1f, 1f), 0f, R(-1f, 1f));
                s.y = CesetZemini(s) + 0.014f;
                Karo("Kan_Sicrama", s, new Vector2(1.3f, 1.3f), R(0, 360), mKan[2 + i % 2], grp);
            }
        }
        // surukleme izi ve damlalar: kontrol noktasina dogru
        Karo("Kan_Surukleme", Z(-1.2f, -31.5f) + Vector3.up * 0.013f, new Vector2(1.1f, 3.2f), 8f, mKan[4], grp);
        Karo("Kan_Damla", Z(1.6f, -43.6f) + Vector3.up * 0.013f, new Vector2(1.4f, 1.4f), 40f, mKan[5], grp);
        Karo("Kan_Damla", Z(-2.4f, -17.0f) + Vector3.up * 0.013f, new Vector2(1.2f, 1.2f), 120f, mKan[5], grp);
        L("Ceset: " + i);
    }

    // Ceset once alti duz, engelsiz bir yere alinir (bordur / kaldirim kenarina, araca ya da bariyere denk geliyorsa en
    // cok 2 m kaydirilir), sonra kucuk bir egim (+-12 derece) ve yukseklik aramasiyla oturtulur: hicbir noktasi zeminin
    // altinda kalmaz, en alttaki noktalari zemine olabildigince yaslanir.
    public static string CesetiZemineOturt(GameObject kok)
    {
        Physics.SyncTransforms();
        var yerel = new List<Vector3>();
        foreach (var mf in kok.GetComponentsInChildren<MeshFilter>())
        {
            var v = mf.sharedMesh.vertices;
            for (int i = 0; i < v.Length; i += 2) yerel.Add(kok.transform.InverseTransformPoint(mf.transform.TransformPoint(v[i])));
        }
        if (yerel.Count == 0) return "nokta yok";
        float yaricap = yerel.Max(p => new Vector2(p.x, p.z).magnitude);
        var zemin = new ZeminIzgarasi(kok.transform.position, yaricap + 1.3f);
        float enAlt = yerel.Min(p => p.y);
        // carpistiricisi olmayan ince-uzun cisimler (lamba / tabela diregi, yangin muslugu): renderer sinirlari engel sayilir
        var direkler = new List<Bounds>();
        Vector3 c0 = kok.transform.position;
        foreach (var r in Object.FindObjectsOfType<MeshRenderer>())
        {
            Bounds rb = r.bounds;
            if (rb.size.y < 0.4f || rb.size.x > 1.6f || rb.size.z > 1.6f || rb.min.y > 0.6f) continue;
            if (r.transform.IsChildOf(kok.transform) || AtasiVar(r.transform, "Bitkiler")) continue;
            if (new Vector2(rb.center.x - c0.x, rb.center.z - c0.z).magnitude > yaricap + 3.5f) continue;
            direkler.Add(rb);
        }

        // 1) alti duz ve engelsiz yer: zemin yukseklik farki 2 cm'den az ve kol/bacak araca, bariyere, cite (ya da zombi
        //    gecit koridoruna) girmiyorsa yer degismez; degilse en cok 2 m kaydirilir / 90 dereceye kadar cevrilir
        Vector3 p0 = kok.transform.position;
        Quaternion r0 = kok.transform.rotation;
        float enIyiYer = float.MaxValue;
        Vector3 iyiYer = p0; float iyiDon = 0f;
        var kaymalar = new[] { 0f, -0.35f, 0.35f, -0.7f, 0.7f, -1f, 1f, -1.5f, 1.5f, -2f, 2f };
        foreach (float dx in kaymalar)
            foreach (float dz in kaymalar)
                foreach (float dy in new[] { 0f, -20f, 20f, -40f, 40f, -60f, 60f, 90f })
                {
                    Vector3 yer = p0 + new Vector3(dx, 0f, dz);
                    var q = Quaternion.Euler(0f, dy, 0f) * r0;
                    float alt = float.MaxValue, ust = float.MinValue;
                    int engel = 0;
                    for (int i = 0; i < yerel.Count; i++)
                    {
                        Vector3 w = yer + q * yerel[i];
                        float zy = zemin.Al(w);
                        alt = Mathf.Min(alt, zy); ust = Mathf.Max(ust, zy);
                        // ince direkler seyrek ornekte araya kacar: direk kontrolu sik (ucuz), carpistirici kontrolu seyrek
                        if (i % 3 == 0)
                        {
                            var h = new Vector3(w.x, zy + (yerel[i].y - enAlt) + 0.02f, w.z);
                            if (DireGiriyor(direkler, h) || (i % 24 == 0 && (YasakAlanda(w) || EngeleGiriyor(h)))) engel++;
                        }
                    }
                    float fark = ust - alt;
                    float puan = (fark > 0.02f ? 10f + fark : 0f) + (engel > 0 ? 10f + engel * 0.05f : 0f)
                                 + 0.3f * new Vector2(dx, dz).magnitude + 0.002f * Mathf.Abs(dy);
                    if (puan < enIyiYer) { enIyiYer = puan; iyiYer = yer; iyiDon = dy; }
                }
        if (enIyiYer >= 10f) L("UYARI: " + kok.name + " icin duz/engelsiz yer bulunamadi (puan " + enIyiYer.ToString("F2", C) + ")");
        L(string.Format(C, "   {0}: cevrede {1} carpistiricisiz ince cisim (direk vb.) engel sayildi", kok.name, direkler.Count));
        kok.transform.SetPositionAndRotation(iyiYer, Quaternion.Euler(0f, iyiDon, 0f) * r0);

        // 2) egim + yukseklik
        var noktalar = yerel.Select(lp => kok.transform.TransformPoint(lp)).ToList();
        Vector3 merkez = Vector3.zero;
        foreach (var p in noktalar) merkez += p;
        merkez /= noktalar.Count;
        var yukseklik = new float[noktalar.Count];
        int altKisim = Mathf.Max(1, noktalar.Count * 15 / 100);
        float enIyi = float.MaxValue, iyiX = 0f, iyiZ = 0f, iyiKaldir = 0f;
        for (float ax = -12f; ax <= 12.01f; ax += 1.5f)
            for (float az = -12f; az <= 12.01f; az += 1.5f)
            {
                var q = Quaternion.Euler(ax, 0f, az);
                float kaldir = float.MinValue;
                for (int i = 0; i < noktalar.Count; i++)
                {
                    Vector3 p = merkez + q * (noktalar[i] - merkez);
                    yukseklik[i] = p.y - zemin.Al(p);
                    kaldir = Mathf.Max(kaldir, -yukseklik[i]);
                }
                kaldir += 0.004f;
                // temas: en alttaki %15'in zeminden ortalama yuksekligi (kucuk = govde zemine yaslanmis); egim az tercih edilir
                System.Array.Sort(yukseklik);
                float ort = 0f;
                for (int i = 0; i < altKisim; i++) ort += yukseklik[i] + kaldir;
                float puan = ort / altKisim + 0.0015f * (Mathf.Abs(ax) + Mathf.Abs(az));
                if (puan < enIyi) { enIyi = puan; iyiX = ax; iyiZ = az; iyiKaldir = kaldir; }
            }
        var qq = Quaternion.Euler(iyiX, 0f, iyiZ);
        kok.transform.position = merkez + qq * (kok.transform.position - merkez) + Vector3.up * iyiKaldir;
        kok.transform.rotation = qq * kok.transform.rotation;
        Vector3 kayma = iyiYer - p0;
        return string.Format(C, "{0}egim ({1:F1}, {2:F1}) derece, {3:F2} m kaldirildi",
            kayma.sqrMagnitude > 0.0001f || iyiDon != 0f ? string.Format(C, "duz yere alindi ({0:F2}, {1:F2}) m / {2:F0} derece, ", kayma.x, kayma.z, iyiDon) : "",
            iyiX, iyiZ, iyiKaldir);
    }

    // Noktadaki zemin yuksekligi: ZeminY ya da altindaki "Yol" carpistiricisi (bordur gibi), hangisi yuksekse.
    static float CesetZemini(Vector3 p)
    {
        float h = ZeminY(p);
        foreach (var v in Physics.RaycastAll(new Vector3(p.x, 3f, p.z), Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore))
            if (v.collider.CompareTag("Yol")) h = Mathf.Max(h, v.point.y);
        return h;
    }

    static readonly Collider[] engelTampon = new Collider[8];

    // Zombilerin kontrol noktasina gectigi iki bariyer gecidinin yaklasma koridorlari (x, z, genislik, boy): ceset
    // buraya uzanirsa zombiler govdenin icinden yurur.
    static readonly Rect[] cesetYasakAlanlari = { new Rect(-3.7f, -47f, 2.4f, 14f), new Rect(1.3f, -47f, 2.4f, 14f) };

    static bool AtasiVar(Transform t, string ad)
    {
        for (var a = t.parent; a != null; a = a.parent) if (a.name == ad) return true;
        return false;
    }

    static bool DireGiriyor(List<Bounds> direkler, Vector3 p)
    {
        foreach (var b in direkler)
            if (p.x > b.min.x - 0.04f && p.x < b.max.x + 0.04f && p.z > b.min.z - 0.04f && p.z < b.max.z + 0.04f && p.y < b.max.y) return true;
        return false;
    }

    static bool YasakAlanda(Vector3 p)
    {
        foreach (var r in cesetYasakAlanlari) if (r.Contains(new Vector2(p.x, p.z))) return true;
        return false;
    }

    // Noktada zemin disi (tetikleyici olmayan) bir carpistirici var mi: arac, bariyer, cit, varil...
    static bool EngeleGiriyor(Vector3 p)
    {
        int n = Physics.OverlapSphereNonAlloc(p, 0.03f, engelTampon, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++) if (!engelTampon[i].CompareTag("Yol")) return true;
        return false;
    }

    // Ceset icin zemin yuksekligi: ZeminY ile "Yol" etiketli carpistiricilarin (bordur gibi ZeminY'nin bilmedigi
    // yukseltiler dahil) en yuksegi; 2.5 cm izgara, basamak kenarinda komsu hucrelerin en yuksegi alinir (batma olmasin).
    class ZeminIzgarasi
    {
        const float Hucre = 0.025f;
        readonly Vector2 min;
        readonly int n;
        readonly float[] y;

        public ZeminIzgarasi(Vector3 merkez, float yaricap)
        {
            min = new Vector2(merkez.x - yaricap, merkez.z - yaricap);
            n = Mathf.CeilToInt(2f * yaricap / Hucre) + 1;
            y = new float[n * n];
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                {
                    y[i * n + j] = CesetZemini(new Vector3(min.x + i * Hucre, 0f, min.y + j * Hucre));
                }
        }

        public float Al(Vector3 p)
        {
            int i = Mathf.Clamp(Mathf.FloorToInt((p.x - min.x) / Hucre), 0, n - 2);
            int j = Mathf.Clamp(Mathf.FloorToInt((p.z - min.y) / Hucre), 0, n - 2);
            return Mathf.Max(Mathf.Max(y[i * n + j], y[(i + 1) * n + j]), Mathf.Max(y[i * n + j + 1], y[(i + 1) * n + j + 1]));
        }
    }

    // Zombi prefabini olum klibinin son karesinde dondurup statik meshe "pisirir" (Animator / script yok, ucuz).
    // Olum klipleri (Mixamo) govdenin dusup yere yatmasini KOK HAREKETIYLE tasiyor (donus ve yukseklik koke
    // pisirilmemis): tek kare kok hareketi kapali orneklenince govde yarisi havada yarisi zeminde kaliyordu. Klip bastan
    // sona kok hareketi acik oynatilir, sonra govde kokun ortasina alinir.
    public static GameObject CesetYap(string prefabAdi, string ad, Transform grp)
    {
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Zombies/" + prefabAdi + ".prefab");
        if (pf == null) { L("UYARI: ceset prefabi yok " + prefabAdi); return null; }
        var z = (GameObject)PrefabUtility.InstantiatePrefab(pf);
        z.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        foreach (var mb in z.GetComponents<MonoBehaviour>()) mb.enabled = false;
        var ajan = z.GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (ajan != null) ajan.enabled = false;
        var an = z.GetComponent<Animator>();
        an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        an.applyRootMotion = true;
        an.Rebind();
        an.Play("Death", 0, 0f);
        an.Update(0f);
        float sure = an.GetCurrentAnimatorStateInfo(0).length;
        const float adim = 1f / 60f;
        for (float t = 0f; t < sure - 0.0001f; t += adim) an.Update(Mathf.Min(adim, sure - t));
        var kok = new GameObject(ad);
        kok.transform.SetParent(grp, false);
        KarantinaKurulum.Klasor(KarantinaKurulum.ModelKlasor + "/Uretilen");
        int k = 0;
        foreach (var s in z.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var m = new Mesh { name = ad + "_" + s.name };
            s.BakeMesh(m, false);          // SMR yerel uzayinda, olceksiz: donusumu asagida aynen veriyoruz
            m.RecalculateBounds();
            string yol = KarantinaKurulum.ModelKlasor + "/Uretilen/" + ad + "_" + (k++) + ".asset";
            AssetDatabase.DeleteAsset(yol);
            AssetDatabase.CreateAsset(m, yol);
            var g = new GameObject(s.name);
            g.transform.SetParent(kok.transform, false);
            g.transform.SetPositionAndRotation(s.transform.position, s.transform.rotation);
            g.transform.localScale = s.transform.lossyScale;
            g.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = g.AddComponent<MeshRenderer>();
            mr.sharedMaterials = s.sharedMaterials;
            Statik(g);
        }
        L(string.Format(C, "{0}: olum klibi {1:F2} sn kok hareketiyle oynatildi; kok {2} / {3:F0} derece kaydi", ad, sure,
            z.transform.position.ToString("F2"), Quaternion.Angle(Quaternion.identity, z.transform.rotation)));
        Object.DestroyImmediate(z);
        // govde kokun ortasina (XZ): yerlestirme noktasi ve altindaki kan golu govdeyle ust uste gelsin
        var rs = kok.GetComponentsInChildren<Renderer>();
        if (rs.Length > 0)
        {
            Bounds b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            Vector3 kay = new Vector3(kok.transform.position.x - b.center.x, 0f, kok.transform.position.z - b.center.z);
            foreach (Transform c in kok.transform) c.position += kay;
        }
        return kok;
    }

    // ================================================================ yanmis arac
    static GameObject yanacakArac;

    static void YanmisArac(Transform grp)
    {
        if (yanacakArac == null) { L("UYARI: yanacak arac yok"); return; }
        foreach (var mr in yanacakArac.GetComponentsInChildren<MeshRenderer>())
            mr.sharedMaterials = mr.sharedMaterials.Select(_ => mYanik).ToArray();
        Vector3 p = yanacakArac.transform.position;
        Karo("Yanik_Iz", p + Vector3.up * 0.012f, new Vector2(5.5f, 4.2f), yanacakArac.transform.eulerAngles.y, mLeke, grp);
        Karo("Moloz", p + new Vector3(1.2f, 0.011f, -1.4f), new Vector2(3.2f, 2.6f), R(0, 360), mMolozYama, grp);
        var duman = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UnityTechnologies/ParticlePack/EffectExamples/Smoke & Steam Effects/Prefabs/SmokeEffect.prefab");
        if (duman != null)
        {
            var d = (GameObject)PrefabUtility.InstantiatePrefab(duman);
            d.transform.SetParent(grp, false);
            d.transform.position = p + Vector3.up * 1.0f;
            DumanSutunu(d);
        }
        var alev = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UnityTechnologies/ParticlePack/EffectExamples/Fire & Explosion Effects/Prefabs/TinyFlames.prefab");
        if (alev != null)
        {
            var a = (GameObject)PrefabUtility.InstantiatePrefab(alev);
            a.transform.SetParent(grp, false);
            a.transform.position = p + yanacakArac.transform.forward * 1.2f + Vector3.up * 0.95f;
        }
        var lg = new GameObject("Kor_Isik");
        lg.transform.SetParent(grp, false);
        lg.transform.position = p + Vector3.up * 1.2f;
        var l = lg.AddComponent<Light>();
        l.type = LightType.Point; l.range = 7f; l.intensity = 2.2f; l.color = new Color(1f, 0.45f, 0.18f); l.shadows = LightShadows.None;
        var ai = lg.AddComponent<AtesIsigi>();
        ai.temelYogunluk = 2.2f; ai.oynama = 1.2f; ai.hiz = 5f;
        L("Yanmis arac: " + p.ToString("F1"));
    }

    // SmokeEffect'in kendi ayari 4-5 m'lik beyaz bulut (gunduz caddenin her yerinden beyaz leke gibi gorunuyordu):
    // yanan arac icin yukselen, ruzgarla hafif egilen gri bir duman sutunu. Prefab'in kok donusu (-58, -91, 90)
    // sifirlanir; yoksa koni yana bakar ve duman yukselmek yerine yere yayilir. Carpisma kapali (yere/cepheye yapismasin).
    public static void DumanSutunu(GameObject d)
    {
        d.transform.rotation = Quaternion.identity;
        d.transform.localScale = Vector3.one;
        var ps = d.GetComponent<ParticleSystem>();
        if (ps == null) return;
        var ana = ps.main;
        ana.simulationSpace = ParticleSystemSimulationSpace.World;
        ana.startSize = new ParticleSystem.MinMaxCurve(0.9f, 1.7f);
        ana.startLifetime = new ParticleSystem.MinMaxCurve(7f, 10f);
        ana.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.3f);
        ana.startRotation = new ParticleSystem.MinMaxCurve(0f, 2f * Mathf.PI);
        ana.startColor = new ParticleSystem.MinMaxGradient(new Color(0.42f, 0.4f, 0.38f, 0.85f), new Color(0.56f, 0.54f, 0.5f, 0.7f));
        ana.maxParticles = 160;
        ana.prewarm = true;   // sahne acilisinda sutun hazir
        var em = ps.emission; em.rateOverTime = 12f;
        var sekil = ps.shape; sekil.enabled = true; sekil.shapeType = ParticleSystemShapeType.Cone; sekil.angle = 8f; sekil.radius = 0.6f;
        sekil.rotation = new Vector3(-90f, 0f, 0f);   // koni ekseni +Y (kok donusu birim)
        var buyu = ps.sizeOverLifetime; buyu.enabled = true;
        buyu.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(1f, 2.6f)));
        var don = ps.rotationOverLifetime; don.enabled = true; don.z = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
        var sayfa = ps.textureSheetAnimation; sayfa.enabled = false;   // tek puf dokusu
        var renk = ps.colorOverLifetime; renk.enabled = true;          // dogarken belirir, yukseldikce acilip solar
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(new Color(0.78f, 0.76f, 0.73f), 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0.7f, 0.5f), new GradientAlphaKey(0f, 1f) });
        renk.color = new ParticleSystem.MinMaxGradient(g);
        var hiz = ps.velocityOverLifetime; hiz.enabled = true; hiz.space = ParticleSystemSimulationSpace.World;
        hiz.x = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);   // hafif ruzgar
        hiz.y = new ParticleSystem.MinMaxCurve(0.1f, 0.3f);
        hiz.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        var gurultu = ps.noise; gurultu.enabled = true;          // kivrilan, cetvel gibi olmayan sutun
        gurultu.strength = 0.3f; gurultu.frequency = 0.3f; gurultu.scrollSpeed = 0.15f; gurultu.quality = ParticleSystemNoiseQuality.Medium;
        var carp = ps.collision; carp.enabled = false;
        var koyu = DumanMalzemesi();
        var pr = d.GetComponent<ParticleSystemRenderer>();
        if (koyu != null && pr != null) pr.sharedMaterial = koyu;
        if (pr != null) { pr.shadowCastingMode = ShadowCastingMode.Off; pr.receiveShadows = false; }
        PrefabUtility.RecordPrefabInstancePropertyModifications(d.transform);
        PrefabUtility.RecordPrefabInstancePropertyModifications(ps);
        if (pr != null) PrefabUtility.RecordPrefabInstancePropertyModifications(pr);
    }

    // ParticlePack'in duman malzemeleri URP donusumunden "onceden carpilmis alfa" modunda kalmis; dokulari buna uygun
    // olmadigi icin parcacik kenarlari beyaz kare gibi ciziliyordu. Kopyasi: normal alfa karisimi, gri ton (cok koyu
    // tonda duman koyu cephelerin onunde hic secilmiyordu; Lit golgelemeyle gunduz orta gri, gece kor isigiyla turuncu).
    static Material DumanMalzemesi()
    {
        var kaynak = AssetDatabase.LoadAssetAtPath<Material>("Assets/UnityTechnologies/ParticlePack/EffectExamples/Fire & Explosion Effects/Materials/SmokeDark.mat");
        if (kaynak == null) { L("UYARI: SmokeDark malzemesi yok"); return null; }
        string yol = AtmMat + "/Duman_Koyu.mat";
        AssetDatabase.DeleteAsset(yol);
        var m = new Material(kaynak);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        // "speküleri koru" acikken URP karisimi her dogrulamada onceden carpilmis alfaya geri ceviriyor (bkz. mLeke)
        m.SetFloat("_BlendModePreserveSpecular", 0f);
        m.SetFloat("_FlipbookMode", 0f);
        m.SetFloat("_FlipbookBlending", 0f);
        m.SetFloat("_ZWrite", 0f);
        // golge almaz: sutun bina golgesinden cikarken yumusak bulutun ustunde keskin, parlak bir serit olusuyordu
        m.SetFloat("_ReceiveShadows", 0f);
        // yumusak parcacik kapali: derinlik dokusu sadece Very High/Ultra kalitede var, digerlerinde sonuc tutarsiz olur;
        // sutun binalardan 10 m+ uzakta ve parcacik dogarken alfasi 0 (araca degdigi yer gorunmez)
        m.SetFloat("_SoftParticlesEnabled", 0f);
        BaseShaderGUI.SetMaterialKeywords(m, null, UnityEditor.Rendering.Universal.ShaderGUI.ParticleGUI.SetMaterialKeywords);
        m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.DisableKeyword("_FLIPBOOKBLENDING_ON");
        m.DisableKeyword("_SOFTPARTICLES_ON");
        m.EnableKeyword("_RECEIVE_SHADOWS_OFF");
        m.SetColor("_BaseColor", new Color(0.72f, 0.7f, 0.66f, 1f));
        // paketin dokusu kenarlari seffaf olmayan bir atlas: kendi yumusak puf dokumuz
        var puf = AssetDatabase.LoadAssetAtPath<Texture2D>(AD("duman_rgba.png"));
        if (puf != null) { m.SetTexture("_BaseMap", puf); m.SetTexture("_MainTex", puf); }
        else L("UYARI: duman dokusu yok");
        m.renderQueue = 3000;
        AssetDatabase.CreateAsset(m, yol);
        return m;
    }

    // ================================================================ havadaki kul / toz
    // Sehirde yanginlar var: oyuncunun cevresinde havada yavasca suzulen, ruzgarla kayan seyrek kul / toz zerrecikleri.
    // Kameraya bagli ama dunya uzayinda (oyuncu yururken zerrecikler havada kalir); ekranda en cok %1.2 boyunda, kameraya
    // 0.3-1.2 m'den yakin olanlar soner (yuze yapisan leke olmasin). Lit: gece sadece lamba / fener isiginda secilir.
    static void KulParcaciklari()
    {
        var kam = Object.FindObjectsOfType<Camera>(true).FirstOrDefault(c => c.CompareTag("MainCamera"));
        if (kam == null) { L("UYARI: kul icin oyuncu kamerasi yok"); return; }
        var eski = kam.transform.Find("Kul_Zerrecikleri");
        if (eski != null) Object.DestroyImmediate(eski.gameObject);
        var go = new GameObject("Kul_Zerrecikleri");
        go.transform.SetParent(kam.transform, false);
        var ps = go.AddComponent<ParticleSystem>();
        var ana = ps.main;
        ana.loop = true;
        ana.prewarm = true;
        ana.simulationSpace = ParticleSystemSimulationSpace.World;
        ana.scalingMode = ParticleSystemScalingMode.Local;
        ana.startLifetime = new ParticleSystem.MinMaxCurve(9f, 14f);
        ana.startSpeed = 0f;
        ana.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.032f);
        ana.startRotation = new ParticleSystem.MinMaxCurve(0f, 2f * Mathf.PI);
        ana.startColor = new ParticleSystem.MinMaxGradient(new Color(0.82f, 0.8f, 0.76f, 0.75f), new Color(0.55f, 0.53f, 0.5f, 0.55f));
        ana.maxParticles = 600;
        var em = ps.emission; em.rateOverTime = 40f;
        var sekil = ps.shape;
        sekil.enabled = true; sekil.shapeType = ParticleSystemShapeType.Box;
        sekil.scale = new Vector3(26f, 9f, 26f); sekil.position = new Vector3(0f, 1.5f, 4f);
        var hiz = ps.velocityOverLifetime; hiz.enabled = true; hiz.space = ParticleSystemSimulationSpace.World;
        hiz.x = new ParticleSystem.MinMaxCurve(0.2f, 0.55f);     // ayni ruzgar: yanmis arac dumani da +x'e egilir
        hiz.y = new ParticleSystem.MinMaxCurve(-0.16f, -0.04f);
        hiz.z = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);
        var gurultu = ps.noise; gurultu.enabled = true;
        gurultu.strength = 0.25f; gurultu.frequency = 0.35f; gurultu.scrollSpeed = 0.1f; gurultu.quality = ParticleSystemNoiseQuality.Low;
        var renk = ps.colorOverLifetime; renk.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
        renk.color = new ParticleSystem.MinMaxGradient(g);
        var pr = go.GetComponent<ParticleSystemRenderer>();
        pr.renderMode = ParticleSystemRenderMode.Billboard;
        pr.sharedMaterial = KulMalzemesi();
        pr.shadowCastingMode = ShadowCastingMode.Off;
        pr.receiveShadows = false;
        pr.minParticleSize = 0f;
        pr.maxParticleSize = 0.012f;
        L("Havada kul / toz: kameraya bagli, 26 x 9 x 26 m, 40 zerrecik/sn");
    }

    static Material KulMalzemesi()
    {
        var kaynak = AssetDatabase.LoadAssetAtPath<Material>(AtmMat + "/Duman_Koyu.mat");
        if (kaynak == null) { L("UYARI: kul icin duman malzemesi yok"); return null; }
        string yol = AtmMat + "/Kul.mat";
        AssetDatabase.DeleteAsset(yol);
        var m = new Material(kaynak);
        m.SetColor("_BaseColor", new Color(0.86f, 0.84f, 0.8f, 1f));
        m.SetFloat("_CameraFadingEnabled", 1f);
        m.SetFloat("_CameraNearFadeDistance", 0.3f);
        m.SetFloat("_CameraFarFadeDistance", 1.2f);
        BaseShaderGUI.SetMaterialKeywords(m, null, UnityEditor.Rendering.Universal.ShaderGUI.ParticleGUI.SetMaterialKeywords);
        m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.DisableKeyword("_SOFTPARTICLES_ON");
        m.EnableKeyword("_RECEIVE_SHADOWS_OFF");
        AssetDatabase.CreateAsset(m, yol);
        return m;
    }

    // ================================================================ tabelalar
    // Iki direkli serbest tabela (n yonune bakar). Tahta/metal pano + iki boru direk.
    static void Tabela(string ad, Material yuz, Vector3 taban, Vector3 n, Vector2 boyut, float yukseklik, Transform grp)
    {
        var g = new GameObject(ad).transform;
        g.SetParent(grp, false);
        Vector3 yan = Vector3.Cross(Vector3.up, n).normalized;
        Vector3 merkez = taban + Vector3.up * (yukseklik + boyut.y * 0.5f);
        // pano kalinligi ve arka yuz (yuz karosu panonun on yuzunun 7 mm onunde)
        Vector3 k1 = merkez - n * 0.03f - yan * boyut.x * 0.5f - Vector3.up * boyut.y * 0.5f;
        Vector3 k2 = merkez - n * 0.005f + yan * boyut.x * 0.5f + Vector3.up * boyut.y * 0.5f;
        Kutu(ad + "_Pano", Vector3.Min(k1, k2), Vector3.Max(k1, k2), mDirek, mDirek, 1f, g, false);
        var on = DuvarKarosu(ad + "_Yuz", merkez, n, boyut, yuz, g, 0f, true);
        on.transform.position = merkez + n * 0.002f;
        foreach (float s in new[] { -0.38f, 0.38f })
        {
            Vector3 p = taban + yan * (s * boyut.x);
            Kutu(ad + "_Direk", p + new Vector3(-0.03f, 0f, -0.03f) - n * 0.06f, p + new Vector3(0.03f, yukseklik + boyut.y * 0.92f, 0.03f) - n * 0.06f, mDirek, mDirek, 1f, g, false);
        }
        var bc = g.gameObject.AddComponent<BoxCollider>();   // g dunya orijininde: sinirlar dogrudan yerel
        Bounds b = new Bounds(merkez, Vector3.zero);
        foreach (var r in g.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
        bc.center = b.center; bc.size = b.size + Vector3.one * 0.02f;
        Yurunmez(g.gameObject);
        g.gameObject.AddComponent<YuzeySesi>().tur = YuzeySesi.Tur.Metal;
        Statik(g.gameObject);
    }

    static void Tabelalar(Transform grp)
    {
        // kontrol noktasinin onu (kuzeye, gelenlere bakar)
        Tabela("Tabela_Dur", mTabela["tabela_dur"], Z(6.6f, -38.6f), Vector3.forward, new Vector2(1.3f, 0.65f), 1.15f, grp);
        DuvarKarosu("Tabela_Karantina", new Vector3(-7.1f, 1.45f, -40.53f), Vector3.forward, new Vector2(1.35f, 0.84f), mTabela["tabela_karantina"], grp, R(-2f, 2f), true);
        DuvarKarosu("Tabela_Enfeksiyon", new Vector3(7.1f, 1.45f, -40.53f), Vector3.forward, new Vector2(1.35f, 0.84f), mTabela["tabela_enfeksiyon"], grp, R(-2f, 2f), true);
        // kavsakta tahliye yonu (uzerine sprey: YALAN)
        Tabela("Tabela_Tahliye", mTabela["tabela_tahliye"], Z(-7.8f, 34.2f), Vector3.right, new Vector2(1.5f, 0.75f), 1.35f, grp);
        // pencereye konmus karton (dogu, ikinci kat)
        var aday = pencereler.Where(w => w.n == Vector3.left && w.p.y > 5f && w.p.y < 8.5f && w.p.z > -10f && w.p.z < 30f).ToList();
        if (aday.Count > 0)
        {
            var w = aday[rnd.Next(aday.Count)];
            DuvarKarosu("Karton_YardimEdin", w.p - w.n * 0.06f, w.n, new Vector2(Mathf.Min(w.g * 0.85f, 1.1f), Mathf.Min(w.g * 0.85f, 1.1f) * 0.66f), mKarton, grp, R(-4f, 4f), false);
        }
        L("Tabelalar: 5");
    }

    // ================================================================ dikkat seridi
    // a'dan b'ye hafif sarkik serit (iki yuzlu ince serit mesh, doku boyunca doser).
    static void Serit(string ad, Vector3 a, Vector3 b, float sarkma, Transform grp)
    {
        const int N = 8; const float gen = 0.075f;
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        float L = Vector3.Distance(a, b);
        Vector3 d = (b - a).normalized;
        Vector3 yan = Vector3.Cross(d, Vector3.up).normalized;
        Vector3 dik = Vector3.Cross(yan, d).normalized * gen * 0.5f;
        for (int i = 0; i <= N; i++)
        {
            float t = i / (float)N;
            Vector3 p = Vector3.Lerp(a, b, t) + Vector3.down * sarkma * 4f * t * (1 - t);
            v.Add(p + dik); v.Add(p - dik);
            uv.Add(new Vector2(t * L / 2f, 1f)); uv.Add(new Vector2(t * L / 2f, 0f));
            if (i < N) { int k = i * 2; tri.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 }); }
        }
        var m = new Mesh { name = ad };
        m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        string yol = KarantinaKurulum.ModelKlasor + "/Uretilen/" + ad + ".asset";
        AssetDatabase.DeleteAsset(yol);
        AssetDatabase.CreateAsset(m, yol);
        var go = new GameObject(ad);
        go.transform.SetParent(grp, false);
        go.AddComponent<MeshFilter>().sharedMesh = m;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mSerit;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        Statik(go);
    }

    static void Seritler(Transform grp)
    {
        int i = 0;
        // kontrol noktasi tel orgulerinin ustunde iki sira
        foreach (float x in new[] { -1f, 1f })
            foreach (float y in new[] { 1.05f, 0.6f })
                Serit("Serit_Kontrol_" + (i++), new Vector3(5.3f * x, y + 0.15f, -40.52f), new Vector3(8.85f * x, y + 0.15f, -40.52f), 0.04f, grp);
        // yanmis aracin cevresi: kopmus, sarkan seritler
        if (yanacakArac != null)
        {
            Vector3 p = yanacakArac.transform.position;
            Serit("Serit_Arac_" + (i++), p + new Vector3(-3.2f, 0.95f, -2.6f), p + new Vector3(2.9f, 0.9f, -2.8f), 0.18f, grp);
            Serit("Serit_Arac_" + (i++), p + new Vector3(2.9f, 0.9f, -2.8f), p + new Vector3(3.3f, 0.15f, 0.4f), 0.05f, grp);
        }
        // ara sokagin bati agzinda lamba direginden sarkan kopuk serit
        Serit("Serit_AraBati_" + (i++), new Vector3(-20f, 2.1f, 37.25f), new Vector3(-18.2f, 0.18f, 38.9f), 0.02f, grp);
        L("Serit: " + i);
    }

    // ================================================================ grafiti, afis, kursun delikleri
    static void Grafitiler(Transform grp)
    {
        // yalnizca caddeye bakan duz zemin kat duvarlari; her grafiti ayri binada
        var duvarlar = duzDuvarlar.Where(d => d.p.z > -62f && d.p.z < 92f).OrderBy(_ => rnd.Next()).ToList();
        var kullanilan = new HashSet<string>();
        int g = 0;
        foreach (var d in duvarlar)
        {
            if (g >= mGrafiti.Length) break;
            if (kullanilan.Contains(d.bina)) continue;
            kullanilan.Add(d.bina);
            var m = mGrafiti[g++];
            DuvarKarosu("Grafiti_" + g, d.p + Vector3.up * R(1.35f, 1.9f), d.n, new Vector2(2.8f, 0.7f), m, grp, R(-3f, 3f));
        }
        // salgin afisleri: kalan duz duvarlara (bir binaya en fazla bir)
        int a = 0;
        foreach (var d in duvarlar.Where(x => !kullanilan.Contains(x.bina)))
        {
            if (a >= 7) break;
            kullanilan.Add(d.bina);
            DuvarKarosu("Afis_Salgin_" + (++a), d.p + Vector3.up * R(1.45f, 1.7f) + Vector3.Cross(Vector3.up, d.n) * R(-0.6f, 0.6f), d.n, new Vector2(0.6f, 0.84f), mAfis, grp, R(-4f, 4f));
        }
        L($"Grafiti: {g}, afis: {a}");
    }

    static readonly List<GameObject> kursunHedefleri = new List<GameObject>();

    static void KursunDelikleri(Transform grp)
    {
        int i = 0;
        // kontrol noktasinin on bariyerleri - askerlerin catistigi hat. Bariyerin yuzu egimli: gercek yuzeyi bulmak icin
        // gecici mesh carpistiricisiyla isin atilir, delikler yuzeye yaslanir.
        foreach (var b in kursunHedefleri.Where(x => x != null))
        {
            var bc = b.GetComponent<BoxCollider>();
            if (bc == null) continue;
            Bounds w = bc.bounds;   // (devre disi carpistiricinin sinirlari sifir doner - once oku)
            var gecici = new List<MeshCollider>();
            foreach (var mf in b.GetComponentsInChildren<MeshFilter>()) { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; gecici.Add(mc); }
            bool eski = bc.enabled; bc.enabled = false;
            Physics.SyncTransforms();
            // birkac deneme: bariyerin altindaki forklift bosluguna denk gelen isin bos cikabilir
            RaycastHit hit = default;
            for (int deneme = 0; deneme < 6 && hit.collider == null; deneme++)
            {
                var isin = new Ray(new Vector3(w.center.x + R(-0.3f, 0.3f), w.min.y + w.size.y * R(0.45f, 0.7f), w.max.z + 1f), Vector3.back);
                hit = Physics.RaycastAll(isin, 3f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)
                             .FirstOrDefault(h => gecici.Contains(h.collider as MeshCollider));
            }
            if (hit.collider != null)
                DuvarKarosu("Kursun_Bariyer_" + (++i), hit.point, hit.normal, new Vector2(0.8f, 0.8f) * R(0.8f, 1.1f), mKursun, grp, R(0, 360));
            else
                L($"  kursun izi: {b.name} yuzeyi bulunamadi");
            foreach (var mc in gecici) Object.DestroyImmediate(mc);
            bc.enabled = eski;
        }
        // kontrol noktasinin yanindaki binalarin duz zemin kat duvarlari
        foreach (var d in duzDuvarlar.Where(x => x.p.z > -62f && x.p.z < -20f && Mathf.Abs(x.p.x) > 8.5f).Take(5))
            DuvarKarosu("Kursun_Duvar_" + (++i), d.p + Vector3.up * R(1.2f, 2.3f) + Vector3.Cross(Vector3.up, d.n) * R(-0.8f, 0.8f), d.n, new Vector2(1.2f, 1.2f), mKursun, grp, R(0, 360));
        Physics.SyncTransforms();
        L("Kursun delikleri: " + i);
    }

    // ================================================================ dukkan tabelalari ve tenteler
    static void DukkanTabelalari(Transform grp)
    {
        int t = 0, te = 0;
        foreach (var d in dukkanUstleri.OrderBy(_ => rnd.Next()))
        {
            Vector3 yan = Vector3.Cross(Vector3.up, d.n);
            float gen = Mathf.Clamp(d.g + 0.9f, 1.8f, 2.6f);
            // dukkanin ya tentesi (bas hizasinin ustunden egik kumas) ya da kepengin ustunde levhasi olur
            if (te < 6 && Sans(0.4f))
            {
                Tente("Tente_" + (++te), d.p + Vector3.up * 0.62f, d.n, gen, mTente[te % mTente.Length], grp);
                continue;
            }
            if (t >= mDukkan.Length) continue;
            Vector3 merkez = d.p + Vector3.up * 0.33f;
            Vector3 k1 = merkez - yan * gen * 0.5f - Vector3.up * 0.25f, k2 = merkez + yan * gen * 0.5f + Vector3.up * 0.25f + d.n * 0.06f;
            Kutu("Dukkan_Pano_" + (t + 1), Vector3.Min(k1, k2), Vector3.Max(k1, k2), mDirek, mDirek, 1f, grp, false);
            var tabela = DuvarKarosu("Dukkan_Tabela_" + (t + 1), merkez + d.n * 0.055f, d.n, new Vector2(gen - 0.06f, 0.46f), mDukkan[t], grp, 0f, true);
            tabela.transform.position = merkez + d.n * 0.063f;
            t++;
        }
        L($"Dukkan tabelasi: {t}, tente: {te}");
    }

    static void Tente(string ad, Vector3 ustKenar, Vector3 n, float gen, Material m, Transform grp)
    {
        // duvardan 1.1 m disari ve 0.45 m asagi egik duz kumas; uc yuzu sarkik saçak
        Vector3 yan = Vector3.Cross(Vector3.up, n);
        Vector3 a = ustKenar + Vector3.up * 0.0f, b = ustKenar + n * 1.1f - Vector3.up * 0.45f;
        var v = new List<Vector3> { a - yan * gen * 0.5f, a + yan * gen * 0.5f, b + yan * gen * 0.5f, b - yan * gen * 0.5f,
                                    b - yan * gen * 0.5f - Vector3.up * 0.22f, b + yan * gen * 0.5f - Vector3.up * 0.22f };
        var uv = new List<Vector2> { new Vector2(0, 1), new Vector2(gen / 1.6f, 1), new Vector2(gen / 1.6f, 0.2f), new Vector2(0, 0.2f), new Vector2(0, 0), new Vector2(gen / 1.6f, 0) };
        var tri = new List<int> { 0, 1, 2, 0, 2, 3, 3, 2, 5, 3, 5, 4 };
        var mesh = new Mesh { name = ad };
        mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        string yol = KarantinaKurulum.ModelKlasor + "/Uretilen/" + ad + ".asset";
        AssetDatabase.DeleteAsset(yol);
        AssetDatabase.CreateAsset(mesh, yol);
        var go = new GameObject(ad);
        go.transform.SetParent(grp, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = m;
        Statik(go);
    }

    // ================================================================ gece icerden yanan pencereler
    static void YananPencereler(Transform grp)
    {
        // ana caddeye bakan ust kat pencereleri; bir binada en fazla bir
        var adaylar = pencereler.Where(w => (w.n == Vector3.left || w.n == Vector3.right) && w.p.y > 4f && w.p.y < 13f && w.p.z > -35f && w.p.z < 85f)
                                .OrderBy(_ => rnd.Next()).ToList();
        var binalar = new HashSet<float>();
        int i = 0;
        foreach (var w in adaylar)
        {
            if (i >= 5) break;
            float anahtar = Mathf.Round(w.p.x) * 1000f + Mathf.Floor(w.p.z / 21f);
            if (!binalar.Add(anahtar)) continue;
            // camini aydinlik (daha saydam) camla degistir, arkasina perdeli isik
            foreach (var mr in w.go.GetComponentsInChildren<MeshRenderer>())
                mr.sharedMaterials = mr.sharedMaterials.Select(x => x == mCam || x == mCamKirik ? mCamAydinlik : x).ToArray();
            var q = DuvarKarosu("Pencere_Isik_" + (i + 1), w.p - w.n * 0.4f, w.n, new Vector2(w.g * 0.95f, w.h * 0.95f), mPencereIsik[i % 3], grp);
            var sl = q.AddComponent<SokakLambasi>();
            sl.parlayanlar = new[] { q.GetComponent<MeshRenderer>() };
            sl.parlayanSira = new[] { 0 };
            sl.parlamaRengi = new Color(1f, 0.85f, 0.7f);
            sl.parlamaGucu = 1.7f;
            sl.yanmaEsigi = 0.35f;
            if (i < 2)
            {
                var lg = new GameObject("Pencere_Isigi");
                lg.transform.SetParent(q.transform, true);
                lg.transform.position = w.p + w.n * 0.25f;
                var l = lg.AddComponent<Light>();
                l.type = LightType.Point; l.range = 5.5f; l.intensity = 2.2f; l.color = new Color(1f, 0.66f, 0.38f); l.shadows = LightShadows.None;
                sl.isiklar = new[] { l };   // yogunlugu SokakLambasi yonetir (gunduz soner)
            }
            else sl.isiklar = new Light[0];
            i++;
        }
        L("Yanan pencere: " + i);
    }

    // ================================================================ kavsak koseleri (madde 9)
    // Ara sokakla ana caddenin kesistigi 4 dis kosede iki cephenin kornis/tac uclari ust uste binmeden bitiyordu
    // (kosede centik). Kose pilastiri (yontma tas gorunumlu) iki cepheden de cikinti yapip birlesimi ortuyor; tepede
    // tac cikintisini kapatan bas kismi.
    static void KoseDolgulari(Transform grp)
    {
        var kit = KitAl("modular_urban_apartments_facade");
        var tac = kit.Al("crown_standard_standard_01");
        var korniz = kit.Al("cornice_standard_standard_01");
        float cikinti = Mathf.Max(tac != null ? -tac.sinir.min.z : 0.4f, korniz != null ? -korniz.sinir.min.z : 0.3f) + 0.06f;
        float tacBoy = tac != null ? tac.sinir.size.y : 0.6f;
        int i = 0;
        foreach (var (kose, sx, sz, h) in new[] { (new Vector3(-9f, 0.15f, 36f), 1f, 1f, 12f), (new Vector3(-9f, 0.15f, 48f), 1f, -1f, 15f),
                                                    (new Vector3(9f, 0.15f, 36f), -1f, 1f, 12f), (new Vector3(9f, 0.15f, 48f), -1f, -1f, 12f) })
        {
            // sx/sz: caddenin oldugu yon (kose noktasindan disari)
            Vector3 a = kose + new Vector3(-sx * 0.25f, 0f, -sz * 0.25f);
            Vector3 b = kose + new Vector3(sx * cikinti, h + 0.1f, sz * cikinti);
            var p = Kutu("Kose_Pilastir_" + (++i), Vector3.Min(a, b), Vector3.Max(a, b), mKoseTasi, mKoseTasi, 0.9f, grp);
            Yurunmez(p);
            Vector3 c = kose + new Vector3(-sx * 0.3f, h - 0.05f, -sz * 0.3f);
            Vector3 d = kose + new Vector3(sx * (cikinti + 0.12f), h + tacBoy + 0.12f, sz * (cikinti + 0.12f));
            var bas = Kutu("Kose_Bas_" + i, Vector3.Min(c, d), Vector3.Max(c, d), mKoseTasi, mKoseTasi, 0.9f, grp);
            Yurunmez(bas);
            // kat kornisi hizasinda ince bilezik
            Vector3 e = kose + new Vector3(-sx * 0.28f, 2.85f, -sz * 0.28f);
            Vector3 f = kose + new Vector3(sx * (cikinti + 0.05f), 3.15f, sz * (cikinti + 0.05f));
            Yurunmez(Kutu("Kose_Bilezik_" + i, Vector3.Min(e, f), Vector3.Max(e, f), mKoseTasi, mKoseTasi, 0.9f, grp));
        }
        L(string.Format(C, "Kose pilastiri: {0} (cikinti {1:F2} m, tac boyu {2:F2} m)", i, cikinti, tacBoy));
    }
}
