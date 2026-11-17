using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Şehir haritası küçültme + ışıklandırma (16.11, kullanıcı: "SampleScene'i biraz küçült, ışıklandırma ekle: sokak lambaları, polis
// sireni, araba farları; hepsi jeneratöre bağlı, hasar aldıkça sönsün, onarılınca dönsün"). SehriDuzenle içinden çağrılır
public static partial class KarantinaSahne
{
    // oyun alanı: kuzeyde z 24 (Blok_Bati ile Blok_Dogu arası), doğuda x 66 (otoparkın doğusu) tel çitle kapalı; batı ve güney eskisi gibi.
    // kapılar (zombi geçer, oyuncu geçemez): kuzey x -12 / 50 (x 36'da devrik otobüs var), doğu z 6 / -27 / -48 (güney çevre yolu;
    // z -70'teki çukur NavMesh'e bağlı değildi). SehirDogmaNoktalari aynı yerleri kullanıyor
    const float KucultKuzeyZ = 24f, KucultDoguX = 66f, KucultKuzeyX0 = -28f, KucultKuzeyX1 = 63f, KucultDoguZ0 = -80f, KucultDoguZ1 = 23f;
    static readonly float[] KuzeyKapilari = { -12f, 50f };
    static readonly float[] DoguKapilari = { 6f, -27f, -48f };
    const float KapiGenisligi = 4.4f, CitParcasi = 12f;

    static void SehirKucult()
    {
        var grp = Alt("Kucultme_Citler", grpEsya);
        int parca = 0, kapi = 0;
        // kuzey çiti: batıdan doğuya, kapılar atlanır
        parca += CitHatti("Cit_Kuzey", new Vector2(KucultKuzeyX0, KucultKuzeyZ), new Vector2(KucultKuzeyX1, KucultKuzeyZ), KuzeyKapilari, true, grp);
        // doğu çiti: güneyden kuzeye
        parca += CitHatti("Cit_Dogu", new Vector2(KucultDoguX, KucultDoguZ0), new Vector2(KucultDoguX, KucultDoguZ1), DoguKapilari, false, grp);
        // kapılarda görünmez duvar (Ignore Raycast: mermi geçer, oyuncu geçemez, NavMesh'e girmez: zombi geçer) ve kapı görünüşü
        foreach (float x in KuzeyKapilari)
        {
            Gecirgen(GorunmezDuvar("Sinir_KuzeyKapi_" + (++kapi), new Vector3(x - KapiGenisligi * 0.5f - 0.3f, -1f, KucultKuzeyZ - 0.25f), new Vector3(x + KapiGenisligi * 0.5f + 0.3f, 6f, KucultKuzeyZ + 0.25f)));
            ZombiKapisi(new Vector3(x, 0f, KucultKuzeyZ), Vector3.back, grp);
        }
        foreach (float z in DoguKapilari)
        {
            Gecirgen(GorunmezDuvar("Sinir_DoguKapi_" + (++kapi), new Vector3(KucultDoguX - 0.25f, -1f, z - KapiGenisligi * 0.5f - 0.3f), new Vector3(KucultDoguX + 0.25f, 6f, z + KapiGenisligi * 0.5f + 0.3f)));
            ZombiKapisi(new Vector3(KucultDoguX, 0f, z), Vector3.left, grp);
        }
        L($"Kucultme: kuzey z {KucultKuzeyZ} (x {KucultKuzeyX0}..{KucultKuzeyX1}), dogu x {KucultDoguX} (z {KucultDoguZ0}..{KucultDoguZ1}); {parca} cit parcasi, {kapi} zombi kapisi");
    }

    // a'dan b'ye çit, kapı aralıkları boş; her parça kendi zemin yüksekliğinde
    static int CitHatti(string ad, Vector2 a, Vector2 b, float[] kapilar, bool xBoyunca, Transform grp)
    {
        var aciklar = new List<(float bas, float son)>();
        float u0 = xBoyunca ? a.x : a.y, u1 = xBoyunca ? b.x : b.y;
        if (u0 > u1) { float t = u0; u0 = u1; u1 = t; }
        var kesikler = new List<float> { u0 };
        foreach (float k in kapilar.OrderBy(k => k)) { kesikler.Add(k - KapiGenisligi * 0.5f); kesikler.Add(k + KapiGenisligi * 0.5f); }
        kesikler.Add(u1);
        int n = 0;
        for (int i = 0; i + 1 < kesikler.Count; i += 2)
        {
            float s0 = kesikler[i], s1 = kesikler[i + 1];
            if (s1 - s0 < 0.8f) continue;
            // uzun hattı parçala: zemin eğimi varsa panel havada / gömülü kalmasın
            int adet = Mathf.Max(1, Mathf.CeilToInt((s1 - s0) / CitParcasi));
            for (int p = 0; p < adet; p++)
            {
                float p0 = Mathf.Lerp(s0, s1, p / (float)adet), p1 = Mathf.Lerp(s0, s1, (p + 1) / (float)adet);
                Vector3 pa = xBoyunca ? SZ(p0, a.y) : SZ(a.x, p0);
                Vector3 pb = xBoyunca ? SZ(p1, a.y) : SZ(a.x, p1);
                float y = Mathf.Min(pa.y, pb.y);
                pa.y = y; pb.y = y;
                Cit(ad + "_" + (++n), pa, pb, grp);
            }
        }
        return n;
    }

    // kapı: iki yanda beton bariyer, ortada yere sürüklenmiş kum torbası izi yok (zombi geçsin); üstte sarkan tel ve uyarı tabelası
    static void ZombiKapisi(Vector3 orta, Vector3 iceri, Transform grp)
    {
        Vector3 yan = Vector3.Cross(Vector3.up, iceri).normalized;
        foreach (float s in new[] { -1f, 1f })
        {
            Vector3 p = orta + yan * s * (KapiGenisligi * 0.5f + 1.1f) + iceri * 0.9f;
            p.y = SY(p.x, p.z);
            if (Bos(p, 1.0f)) Esya(Sec("concrete_road_barrier", "concrete_road_barrier_02"), p, Quaternion.LookRotation(yan).eulerAngles.y + R(-8f, 8f), grp);
        }
        // kapının iç tarafına devrik varil / lastik: buradan geliyorlar hissi
        Vector3 q = orta + iceri * 2.6f + yan * R(-1.2f, 1.2f);
        q.y = SY(q.x, q.z);
        // devrilen eşya grpDinamik'e (ebeveyn null), yoksa NavMesh'e statik engel diye girer
        if (Bos(q, 0.5f)) Esya("old_tyre", q, R(0, 360), null, null, 1f, true, true, 9f, true, new Vector3(90f, 0, 0));
    }

    // polis arabası: barikat hattının batısında, kapıya çapraz; tepe lambası kırmızı / mavi çakar (şebekeye bağlı)
    static void SehirPolisAraci()
    {
        var polis = Object.FindObjectsOfType<Transform>(true).FirstOrDefault(t => t.name.StartsWith("Police_car") && !t.IsChildOf(cevre) && t.GetComponentsInChildren<MeshRenderer>(true).Length > 0);
        if (polis == null) { L("UYARI: Police_car yok, siren atlandi"); return; }
        Vector3 hedef = SZ(-11.5f, -45.2f);
        polis.position = hedef;
        polis.rotation = Quaternion.Euler(0f, 118f, 0f);
        Physics.SyncTransforms();
        var rs = polis.GetComponentsInChildren<Renderer>(true);
        Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        // yere otur
        polis.position += Vector3.up * (hedef.y - b.min.y);
        Physics.SyncTransforms();
        b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        EditorUtility.SetDirty(polis);
        L($"Polis arabasi: {polis.position.ToString("F1")} (yukseklik {b.size.y:F2}, boy {b.size.x:F1} x {b.size.z:F1})");

        var kok = new GameObject("Polis_TepeLambasi").transform;
        kok.SetParent(grpIsik, false);
        kok.position = new Vector3(b.center.x, b.max.y + 0.06f, b.center.z);
        kok.rotation = polis.rotation;
        var kirmiziMat = EmisyonMalzemesi("Polis_Kirmizi", new Color(0.6f, 0.05f, 0.03f), new Color(1f, 0.12f, 0.08f) * 4f);
        var maviMat = EmisyonMalzemesi("Polis_Mavi", new Color(0.05f, 0.1f, 0.5f), new Color(0.25f, 0.45f, 1f) * 4f);
        var govdeMat = EmisyonMalzemesi("Polis_LambaGovde", new Color(0.08f, 0.08f, 0.09f), Color.black);
        // lamba çubuğu: siyah taban, iki yanda kırmızı / mavi cam
        var taban = GameObject.CreatePrimitive(PrimitiveType.Cube);
        taban.name = "Cubuk"; Object.DestroyImmediate(taban.GetComponent<Collider>());
        taban.transform.SetParent(kok, false); taban.transform.localPosition = new Vector3(0f, 0.06f, 0f); taban.transform.localScale = new Vector3(1.1f, 0.1f, 0.3f);
        taban.GetComponent<MeshRenderer>().sharedMaterial = govdeMat;
        var camlar = new Renderer[2];
        var isiklar = new Light[2];
        for (int i = 0; i < 2; i++)
        {
            float s = i == 0 ? -1f : 1f;
            var cam = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cam.name = i == 0 ? "Cam_Kirmizi" : "Cam_Mavi"; Object.DestroyImmediate(cam.GetComponent<Collider>());
            cam.transform.SetParent(kok, false); cam.transform.localPosition = new Vector3(s * 0.33f, 0.16f, 0f); cam.transform.localScale = new Vector3(0.42f, 0.14f, 0.26f);
            var mr = cam.GetComponent<MeshRenderer>();
            mr.sharedMaterial = i == 0 ? kirmiziMat : maviMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            camlar[i] = mr;
            var lg = new GameObject(i == 0 ? "Isik_Kirmizi" : "Isik_Mavi");
            lg.transform.SetParent(kok, false);
            lg.transform.localPosition = new Vector3(s * 0.33f, 0.35f, 0f);
            var l = lg.AddComponent<Light>();
            l.type = LightType.Point; l.range = 16f; l.intensity = 14f; l.shadows = LightShadows.None;
            l.color = i == 0 ? new Color(1f, 0.15f, 0.1f) : new Color(0.3f, 0.5f, 1f);
            isiklar[i] = l;
        }
        foreach (var t in kok.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
        var sl = kok.gameObject.AddComponent<SokakLambasi>();
        sl.isiklar = isiklar;
        sl.parlayanlar = new Renderer[0]; sl.parlayanSira = new int[0]; sl.parlamaGucu = 0f;
        sl.yanmaEsigi = 0f; sl.hepYanik = true; sl.projektorDegil = true; sl.kablosuz = true;
        sl.sebekeOnceligi = -8f;
        sl.isikMesafesi = 60f;
        var ai = kok.gameObject.AddComponent<AracIsigi>();
        ai.tur = AracIsigi.Tur.Siren; ai.kirmiziSayisi = 1; ai.camlar = camlar;
        // kapının önüne beton bariyer parçalanmış hissi: arabanın önüne iki koni yerine iki lastik
        foreach (var (dx, dz) in new[] { (2.6f, 1.4f), (-2.4f, -1.6f) })
        {
            var p = SZ(hedef.x + dx, hedef.z + dz);
            if (Bos(p, 0.5f)) Esya("old_tyre", p, R(0, 360), null, null, 1f, true, true, 9f, true, new Vector3(0, 0, R(-10, 10)));
        }
    }

    static Material EmisyonMalzemesi(string ad, Color taban, Color emisyon)
    {
        string yol = SehirMatKlasor + "/" + ad + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, yol); }
        m.SetColor("_BaseColor", taban);
        m.SetFloat("_Smoothness", 0.7f);
        m.SetFloat("_Metallic", 0.1f);
        if (emisyon.maxColorComponent > 0f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emisyon);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    // üsse en yakın üç arabanın farları yanıyor (şebekeye bağlı, erken söner); ön taraf: modelin uzun ekseninin +z ucu
    static void SehirAracFarlari()
    {
        Vector3 us = new Vector3(8f, 0f, -45f);
        var araclar = new List<(Transform t, Bounds b)>();
        foreach (var t in Object.FindObjectsOfType<Transform>(true))
        {
            if (!(t.name.StartsWith("Car_") || t.name.StartsWith("Taxi")) || t.parent == null || t.IsChildOf(cevre)) continue;
            var rs = t.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0 || araclar.Any(a => a.t == t)) continue;
            Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            if (b.center.x > KucultDoguX - 3f || b.center.z > KucultKuzeyZ - 3f) continue;
            araclar.Add((t, b));
        }
        int n = 0;
        foreach (var (t, b) in araclar.OrderBy(a => Vector3.Distance(new Vector3(a.b.center.x, 0f, a.b.center.z), us)).Take(3))
        {
            // yerel uzun eksen
            Bounds yb = YerelSinir(t);
            Vector3 ileri = yb.size.z >= yb.size.x ? Vector3.forward : Vector3.right;
            float yariBoy = ileri == Vector3.forward ? yb.extents.z : yb.extents.x;
            Vector3 yan = ileri == Vector3.forward ? Vector3.right : Vector3.forward;
            float yariEn = ileri == Vector3.forward ? yb.extents.x : yb.extents.z;
            var kok = new GameObject("Arac_Farlari_" + (++n)).transform;
            kok.SetParent(grpIsik, false);
            kok.position = t.position; kok.rotation = t.rotation;
            var isiklar = new Light[2];
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                var lg = new GameObject(i == 0 ? "Far_Sol" : "Far_Sag");
                lg.transform.SetParent(kok, false);
                Vector3 yerel = yb.center + ileri * (yariBoy - 0.1f) + yan * s * (yariEn * 0.62f);
                yerel.y = yb.min.y + yb.size.y * 0.42f;
                lg.transform.localPosition = Vector3.Scale(yerel, t.lossyScale);
                lg.transform.localRotation = Quaternion.LookRotation(ileri + Vector3.down * 0.12f);
                var l = lg.AddComponent<Light>();
                l.type = LightType.Spot; l.spotAngle = 58f; l.innerSpotAngle = 24f; l.range = 20f; l.intensity = 22f;
                l.color = new Color(1f, 0.92f, 0.75f); l.shadows = LightShadows.None;
                isiklar[i] = l;
            }
            var sl = kok.gameObject.AddComponent<SokakLambasi>();
            sl.isiklar = isiklar;
            sl.parlayanlar = new Renderer[0]; sl.parlayanSira = new int[0]; sl.parlamaGucu = 0f;
            sl.yanmaEsigi = 0.3f; sl.projektorDegil = true; sl.kablosuz = true; sl.sebekeOnceligi = 12f; sl.titrek = n == 2;
            sl.isikMesafesi = 50f;
            kok.gameObject.AddComponent<AracIsigi>().tur = AracIsigi.Tur.Far;
            L($"Arac fari: {t.name} {t.position.ToString("F1")} ileri {(ileri == Vector3.forward ? "+z" : "+x")}");
        }
        L("Farli arac: " + n);
    }

    static Bounds YerelSinir(Transform t)
    {
        bool var_ = false;
        Bounds b = new Bounds();
        foreach (var mf in t.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            Bounds mb = mf.sharedMesh.bounds;
            Matrix4x4 m = t.worldToLocalMatrix * mf.transform.localToWorldMatrix;
            for (int k = 0; k < 8; k++)
            {
                Vector3 kose = mb.center + Vector3.Scale(mb.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1));
                Vector3 p = m.MultiplyPoint3x4(kose);
                if (!var_) { b = new Bounds(p, Vector3.zero); var_ = true; } else b.Encapsulate(p);
            }
        }
        return b;
    }

    // oyun alanının içine ek sokak lambaları (otopark kenarları, orta yollar); etraf biraz daha aydınlık, hepsi şebekede
    static void SehirEkLambalari()
    {
        int yeni = 0;
        foreach (var (x, z, yaw) in new[] {
            (-38f, -40f, 90f), (-38f, -14f, 90f), (-38f, 12f, 90f),
            (-14f, 18.5f, 180f), (12f, 18.5f, 180f), (40f, 18.5f, 180f),
            (62f, 12f, -90f), (62f, -12f, -90f), (62f, -38f, -90f),
            (-16f, -30f, 0f), (8f, -26f, 0f), (34f, -30f, 0f), (-10f, -4f, 0f), (26f, -4f, 0f) })
        {
            var p = SZ(x, z);
            if (!Bos(p, 0.3f)) { L($"ek lamba yeri dolu {p.ToString("F1")}"); continue; }
            var lamba = Esya("street_lamp_01", p, yaw, grpIsik);
            if (lamba == null) continue;
            var bc = lamba.GetComponent<BoxCollider>();
            if (bc != null) { bc.size = new Vector3(0.3f, bc.size.y, 0.3f); bc.center = new Vector3(0, bc.size.y * 0.5f, 0); }
            LambaYap(lamba, 16f, 22f, new Color(1f, 0.78f, 0.52f), yeni == 4 || yeni == 11, LightType.Point, false);
            yeni++;
        }
        L("Ek sokak lambasi (16.11): " + yeni);
    }
}
