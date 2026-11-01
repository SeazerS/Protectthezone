using TMPro;
using UnityEngine;

// tek bir yankı: kaydı hologram asker olarak oynatıyor, kayıttaki atış anlarında o yöndeki zombiyi vuruyor
public class Yanki : MonoBehaviour
{
    public static int ToplamIsabet, ToplamOldurme;   // test ve istatistik için

    YankiProtokolu.Kayit kayit;
    GameManager gm;
    float bas, bitis = -1f;
    int kareIndeks, atisIndeks;
    Color renk;
    Material malzeme;
    Transform govde, ust, solBacak, sagBacak, solDiz, sagDiz, namlu, etiketT;
    LineRenderer iz, halka;
    float izBitis, sonSes, hedefBitis, yurumeFaz, hiz;
    Vector3 hedefYon, sonKonum;
    ParticleSystem kivilcim;
    Light parlama;

    static Mesh kapsul, kure, kup, silindir;
    static Material duzMalzeme;

    public bool Aktif => bitis < 0f;

    public static Yanki Olustur(YankiProtokolu.Kayit k, GameManager gm)
    {
        var go = new GameObject((k.kayip ? "KayipYanki_Dalga" : "Yanki_Dalga") + (k.dalga + 1));
        var y = go.AddComponent<Yanki>();
        y.kayit = k;
        y.gm = gm;
        y.bas = Time.time;
        // kaybedilen denemenin yankısı kırmızı
        y.renk = k.kayip ? new Color(1f, 0.28f, 0.22f) : new Color(0.15f, 0.62f, 1f);
        y.Kur();
        return y;
    }

    public void Son()
    {
        if (bitis < 0f) bitis = Time.time;
    }

    // ---------------------------------------------------------------- görünüm
    static void MeshleriHazirla()
    {
        if (kapsul != null) return;
        foreach (var tur in new[] { PrimitiveType.Capsule, PrimitiveType.Sphere, PrimitiveType.Cube, PrimitiveType.Cylinder })
        {
            var g = GameObject.CreatePrimitive(tur);
            var m = g.GetComponent<MeshFilter>().sharedMesh;
            if (tur == PrimitiveType.Capsule) kapsul = m;
            else if (tur == PrimitiveType.Sphere) kure = m;
            else if (tur == PrimitiveType.Cube) kup = m;
            else silindir = m;
            Destroy(g);
        }
        duzMalzeme = new Material(Shader.Find("Sprites/Default"));
    }

    void Kur()
    {
        MeshleriHazirla();
        var kaynak = Resources.Load<Material>("Efektler/Malzeme/YankiHologram");
        malzeme = kaynak != null ? new Material(kaynak) : new Material(duzMalzeme);
        if (malzeme.HasProperty("_Renk")) malzeme.SetColor("_Renk", new Color(renk.r * 1.3f, renk.g * 1.3f, renk.b * 1.3f, 1f));
        else malzeme.color = new Color(renk.r, renk.g, renk.b, 0.5f);

        govde = Bos("Govde", transform, new Vector3(0f, 0.95f, 0f));
        Parca(kapsul, govde, new Vector3(0f, 0.32f, 0f), Quaternion.identity, new Vector3(0.38f, 0.3f, 0.24f));
        Parca(kapsul, govde, new Vector3(0f, 0.02f, 0f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.22f, 0.17f, 0.2f));
        ust = Bos("Ust", govde, new Vector3(0f, 0.5f, 0f));
        var kafa = Bos("Kafa", ust, new Vector3(0f, 0.22f, 0f));
        Parca(kure, kafa, Vector3.zero, Quaternion.identity, new Vector3(0.22f, 0.25f, 0.23f));
        Parca(kup, kafa, new Vector3(0f, 0.02f, 0.1f), Quaternion.identity, new Vector3(0.17f, 0.05f, 0.05f));

        var silah = Bos("Silah", ust, new Vector3(0.12f, -0.08f, 0.26f));
        Parca(kup, silah, new Vector3(0f, 0f, 0.1f), Quaternion.identity, new Vector3(0.06f, 0.1f, 0.5f));
        Parca(silindir, silah, new Vector3(0f, 0.02f, 0.48f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.03f, 0.16f, 0.03f));
        Parca(kup, silah, new Vector3(0f, -0.11f, 0.16f), Quaternion.Euler(15f, 0f, 0f), new Vector3(0.045f, 0.16f, 0.07f));
        Parca(kup, silah, new Vector3(0f, -0.03f, -0.22f), Quaternion.identity, new Vector3(0.05f, 0.09f, 0.22f));
        namlu = Bos("Namlu", silah, new Vector3(0f, 0.02f, 0.66f));
        Uzuv(ust, new Vector3(0.2f, 0f, 0f), silah.localPosition + new Vector3(0f, -0.07f, -0.06f), 0.075f);
        Uzuv(ust, new Vector3(-0.2f, 0f, 0f), silah.localPosition + new Vector3(0f, -0.05f, 0.3f), 0.07f);

        solBacak = Bos("SolBacak", govde, new Vector3(-0.11f, 0f, 0f));
        sagBacak = Bos("SagBacak", govde, new Vector3(0.11f, 0f, 0f));
        solDiz = Bacak(solBacak);
        sagDiz = Bacak(sagBacak);

        // atış izi
        iz = CizgiKur("Iz", transform, 0.035f, 0.01f);
        iz.positionCount = 2;
        iz.useWorldSpace = true;
        iz.enabled = false;

        // ayak altında halka
        halka = CizgiKur("Halka", transform, 0.03f, 0.03f);
        halka.useWorldSpace = false;
        halka.loop = true;
        halka.positionCount = 28;
        for (int i = 0; i < 28; i++)
        {
            float a = i / 28f * Mathf.PI * 2f;
            halka.SetPosition(i, new Vector3(Mathf.Cos(a) * 0.5f, 0.04f, Mathf.Sin(a) * 0.5f));
        }

        // isabette kıvılcım
        var kgo = new GameObject("Kivilcim");
        kgo.transform.SetParent(transform, false);
        kivilcim = kgo.AddComponent<ParticleSystem>();
        kivilcim.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var ana = kivilcim.main;
        ana.duration = 1f;
        ana.loop = false;
        ana.playOnAwake = false;
        ana.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
        ana.startSpeed = new ParticleSystem.MinMaxCurve(2f, 6f);
        ana.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.08f);
        ana.startColor = new Color(renk.r, renk.g, renk.b, 1f);
        ana.simulationSpace = ParticleSystemSimulationSpace.World;
        ana.maxParticles = 200;
        var em = kivilcim.emission;
        em.enabled = false;
        var sekil = kivilcim.shape;
        sekil.shapeType = ParticleSystemShapeType.Sphere;
        sekil.radius = 0.08f;
        var pr = kgo.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = duzMalzeme;
        pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // namlu parlaması
        var lgo = new GameObject("Parlama");
        lgo.transform.SetParent(namlu, false);
        parlama = lgo.AddComponent<Light>();
        parlama.type = LightType.Point;
        parlama.color = renk;
        parlama.range = 4f;
        parlama.intensity = 0f;
        parlama.shadows = LightShadows.None;

        // başının üstünde etiket
        var ego = new GameObject("Etiket");
        etiketT = ego.transform;
        etiketT.SetParent(transform, false);
        etiketT.localPosition = new Vector3(0f, 2.15f, 0f);
        var tm = ego.AddComponent<TextMeshPro>();
        if (gm != null && gm.EnemyCounter != null) tm.font = gm.EnemyCounter.font;
        tm.text = kayit.kayip ? "KAYIP YANKI" : "YANKI - DALGA " + (kayit.dalga + 1);
        tm.fontSize = 2f;
        tm.characterSpacing = 6f;
        tm.alignment = TextAlignmentOptions.Center;
        tm.color = new Color(renk.r, renk.g, renk.b, 0.9f);
        tm.enableWordWrapping = false;
        tm.rectTransform.sizeDelta = new Vector2(6f, 1f);

        sonKonum = kayit.kareler.Count > 0 ? kayit.kareler[0].konum : transform.position;
        transform.position = sonKonum;
    }

    Transform Bacak(Transform kalca)
    {
        Uzuv(kalca, Vector3.zero, new Vector3(0f, -0.46f, 0.02f), 0.1f);
        var diz = Bos("Diz", kalca, new Vector3(0f, -0.46f, 0.02f));
        Uzuv(diz, Vector3.zero, new Vector3(0f, -0.44f, -0.02f), 0.085f);
        Parca(kup, diz, new Vector3(0f, -0.47f, 0.06f), Quaternion.identity, new Vector3(0.1f, 0.06f, 0.24f));
        return diz;
    }

    static Transform Bos(string ad, Transform ust, Vector3 konum)
    {
        var t = new GameObject(ad).transform;
        t.SetParent(ust, false);
        t.localPosition = konum;
        return t;
    }

    void Parca(Mesh m, Transform ust, Vector3 konum, Quaternion donus, Vector3 olcek)
    {
        var g = new GameObject("Parca");
        g.transform.SetParent(ust, false);
        g.transform.localPosition = konum;
        g.transform.localRotation = donus;
        g.transform.localScale = olcek;
        g.AddComponent<MeshFilter>().sharedMesh = m;
        var r = g.AddComponent<MeshRenderer>();
        r.sharedMaterial = malzeme;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
    }

    void Uzuv(Transform ust, Vector3 a, Vector3 b, float kalinlik)
    {
        Vector3 d = b - a;
        Parca(kapsul, ust, (a + b) * 0.5f, Quaternion.FromToRotation(Vector3.up, d), new Vector3(kalinlik, d.magnitude * 0.5f, kalinlik));
    }

    LineRenderer CizgiKur(string ad, Transform ust, float bas, float son)
    {
        var g = new GameObject(ad);
        g.transform.SetParent(ust, false);
        var lr = g.AddComponent<LineRenderer>();
        lr.sharedMaterial = duzMalzeme;
        lr.startWidth = bas;
        lr.endWidth = son;
        lr.startColor = lr.endColor = new Color(renk.r, renk.g, renk.b, 0.85f);
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        return lr;
    }

    // ---------------------------------------------------------------- oynatma
    void Update()
    {
        float t = Time.time - bas;
        if (bitis < 0f && t > kayit.Sure + 0.2f) Son();
        float sonum = bitis > 0f ? Mathf.Clamp01(1f - (Time.time - bitis) / 0.9f) : 1f;
        if (bitis > 0f && sonum <= 0f) { Destroy(gameObject); return; }

        // kayıttaki yer ve bakış
        var k = kayit.kareler;
        if (k.Count == 0) return;
        while (kareIndeks < k.Count - 2 && k[kareIndeks + 1].t <= t) kareIndeks++;
        var a = k[kareIndeks];
        var b = k[Mathf.Min(kareIndeks + 1, k.Count - 1)];
        float u = b.t > a.t ? Mathf.Clamp01((t - a.t) / (b.t - a.t)) : 0f;
        Vector3 konum = Vector3.Lerp(a.konum, b.konum, u);
        float yaw = Mathf.LerpAngle(a.yaw, b.yaw, u);
        float pitch = Mathf.Lerp(a.pitch, b.pitch, u);
        transform.SetPositionAndRotation(konum, Quaternion.Euler(0f, yaw, 0f));

        // yürüme: bacaklar hıza göre sallanıyor
        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        Vector3 fark = konum - sonKonum; fark.y = 0f;
        sonKonum = konum;
        hiz = Mathf.Lerp(hiz, Mathf.Min(fark.magnitude / dt, 9f), 1f - Mathf.Exp(-dt * 8f));
        float genlik = Mathf.Clamp01(hiz / 3f);
        yurumeFaz += dt * (2f + hiz * 1.7f);
        float s = Mathf.Sin(yurumeFaz), c = Mathf.Cos(yurumeFaz);
        solBacak.localRotation = Quaternion.Euler(s * 34f * genlik, 0f, 0f);
        sagBacak.localRotation = Quaternion.Euler(-s * 34f * genlik, 0f, 0f);
        solDiz.localRotation = Quaternion.Euler(Mathf.Max(0f, -c) * 45f * genlik, 0f, 0f);
        sagDiz.localRotation = Quaternion.Euler(Mathf.Max(0f, c) * 45f * genlik, 0f, 0f);
        govde.localPosition = new Vector3(0f, 0.95f + Mathf.Abs(s) * 0.045f * genlik, 0f);

        // nişan: kayıttaki bakış, atış anında hedefe döner
        if (Time.time < hedefBitis) ust.rotation = Quaternion.LookRotation(hedefYon, Vector3.up);
        else ust.localRotation = Quaternion.Euler(-Mathf.Clamp(pitch, -60f, 60f), 0f, 0f);

        // kayıttaki atışlar
        while (Aktif && atisIndeks < kayit.atislar.Count && kayit.atislar[atisIndeks].t <= t)
        {
            Ates(kayit.atislar[atisIndeks]);
            atisIndeks++;
        }

        // hologram: aşağıdan yukarı belirme, jeneratör zayıfsa titreme artıyor
        float guc = YankiProtokolu.Guc();
        float belirme = Aktif ? Mathf.Clamp01(t / 0.9f) * 2.4f : sonum * 2.4f;
        malzeme.SetFloat("_TabanY", konum.y);
        malzeme.SetFloat("_Belirme", belirme);
        malzeme.SetFloat("_Titreme", Mathf.Lerp(0.55f, 0.1f, Mathf.InverseLerp(0.55f, 1f, guc)));
        malzeme.SetFloat("_Alfa", 0.6f * sonum);

        if (iz.enabled && Time.time > izBitis) iz.enabled = false;
        parlama.intensity = Mathf.MoveTowards(parlama.intensity, 0f, dt * 60f);
        halka.startColor = halka.endColor = new Color(renk.r, renk.g, renk.b, 0.6f * sonum * Mathf.Clamp01(t / 0.9f));
    }

    void LateUpdate()
    {
        var kam = Camera.main;
        if (kam != null && etiketT != null) etiketT.rotation = Quaternion.LookRotation(etiketT.position - kam.transform.position);
    }

    void Ates(YankiProtokolu.Atis a)
    {
        Vector3 goz = transform.position + Vector3.up * 1.5f;
        Dusman hedef = null;
        float enIyi = Mathf.Cos(32f * Mathf.Deg2Rad);
        Vector3 hedefNokta = Vector3.zero;
        foreach (var d in Dusman.Hepsi)
        {
            if (d == null || d.OlduMu) continue;
            Vector3 p = d.transform.position + Vector3.up * 1.1f;
            Vector3 f = p - goz;
            float m = f.magnitude;
            if (m > a.menzil || m < 0.5f) continue;
            // kayıttaki yöne yakın olan, eşitse yakındaki
            float puan = Vector3.Dot(f / m, a.yon) - m * 0.002f;
            if (puan <= enIyi || !Gorunur(goz, f / m, m, d)) continue;
            enIyi = puan;
            hedef = d;
            hedefNokta = p;
        }

        Vector3 son;
        if (hedef != null)
        {
            float mesafe = Vector3.Distance(goz, hedefNokta);
            float sacma = a.sacma > 1 ? a.sacma * Mathf.Lerp(0.8f, 0.25f, Mathf.InverseLerp(6f, 25f, mesafe)) : 1f;
            hedef.EnemyHeal(a.hasar * sacma * YankiProtokolu.HasarCarpani * YankiProtokolu.Guc());
            ToplamIsabet++;
            if (hedef.OlduMu) ToplamOldurme++;
            son = hedefNokta;
            kivilcim.transform.position = son;
            kivilcim.Emit(a.sacma > 1 ? 14 : 8);
        }
        else
        {
            son = Physics.Raycast(goz, a.yon, out RaycastHit h, a.menzil, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                ? h.point : goz + a.yon * a.menzil;
        }

        hedefYon = (son - goz).normalized;
        hedefBitis = Time.time + 0.35f;
        ust.rotation = Quaternion.LookRotation(hedefYon, Vector3.up);
        iz.SetPosition(0, namlu.position);
        iz.SetPosition(1, son);
        iz.enabled = true;
        izBitis = Time.time + 0.05f;
        parlama.intensity = 3f;
        AtesSesi(a);
    }

    bool Gorunur(Vector3 goz, Vector3 yon, float mesafe, Dusman d)
    {
        if (!Physics.Raycast(goz, yon, out RaycastHit h, mesafe + 0.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return true;
        return h.collider.GetComponentInParent<Dusman>() == d || h.distance > mesafe - 0.6f;
    }

    // silahın kendi sesi, biraz pes ve kısık: yankı gibi
    void AtesSesi(YankiProtokolu.Atis a)
    {
        if (Time.time < sonSes || gm == null || a.silah < 0 || a.silah >= gm.Weapons.Length) return;
        sonSes = Time.time + 0.09f;
        var silah = gm.Weapons[a.silah] != null ? gm.Weapons[a.silah].GetComponent<SilahTemel>() : null;
        if (silah != null && silah.silahSesi != null) SesCalar.Cal(silah.silahSesi.clip, namlu.position, 0.3f, 0.8f, 0.86f, 3f, 45f);
    }
}
