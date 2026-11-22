using System.Collections.Generic;
using UnityEngine;

// 21.11 (kullanıcı: "jeneratöre gidince silahların güçlendiğini anlamak için silahların üstünde bir efekt lazım"): jeneratör desteği açıkken eldeki
// silahın üstünde mavi-beyaz elektrik arkları gezinir, ufak kıvılcımlar sıçrar, silah hafif mavi aydınlanır. Şarj dolarken seyrek, dolunca sık;
// jeneratörden uzaklaşınca destek söndükçe seyrelir ve söner. Silah değişince yeni silaha geçer. JeneratorDestegi kurar ve her kare günceller
public class SilahGucEfekti : MonoBehaviour
{
    const int ArkSayisi = 3;
    static readonly Color Renk = JeneratorDestegi.Renk;

    Transform silah;
    Bounds yerel;
    bool yerelVar;
    float sonSinir = -10f, sonArk, guc, hedefGuc;
    bool icerde;
    readonly LineRenderer[] cekirdek = new LineRenderer[ArkSayisi], hale = new LineRenderer[ArkSayisi];
    readonly float[] arkBitis = new float[ArkSayisi];
    ParticleSystem kivilcim;
    ParticleSystem.EmissionModule kivilcimEmisyon;
    Light isik;
    readonly List<Renderer> parcalar = new List<Renderer>();
    static Material cizgiMat;

    public static SilahGucEfekti Kur()
    {
        var go = new GameObject("SilahGucEfekti");
        return go.AddComponent<SilahGucEfekti>();
    }

    void Awake()
    {
        if (cizgiMat == null)
        {
            var kaynak = Resources.Load<Material>("Efektler/Malzeme/NamluYildiz_Ek");
            cizgiMat = kaynak != null ? new Material(kaynak) : new Material(Shader.Find("Sprites/Default"));
            cizgiMat.name = "SilahArk";
            if (cizgiMat.HasProperty("_BaseMap")) cizgiMat.SetTexture("_BaseMap", Texture2D.whiteTexture);
            if (cizgiMat.HasProperty("_MainTex")) cizgiMat.SetTexture("_MainTex", Texture2D.whiteTexture);
        }
        for (int i = 0; i < ArkSayisi; i++)
        {
            hale[i] = Cizgi("Hale_" + i, 0.014f);
            cekirdek[i] = Cizgi("Ark_" + i, 0.0035f);
        }
        KivilcimKur();
        var ig = new GameObject("Isik");
        ig.transform.SetParent(transform, false);
        isik = ig.AddComponent<Light>();
        isik.type = LightType.Point;
        isik.color = Renk;
        isik.range = 1.1f;
        isik.intensity = 0f;
        isik.shadows = LightShadows.None;
    }

    LineRenderer Cizgi(string ad, float en)
    {
        var go = new GameObject(ad);
        go.transform.SetParent(transform, false);
        var lr = go.AddComponent<LineRenderer>();
        lr.sharedMaterial = cizgiMat;
        lr.useWorldSpace = false;
        lr.positionCount = 0;
        lr.widthMultiplier = en;
        lr.numCapVertices = 2;
        lr.textureMode = LineTextureMode.Stretch;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        lr.alignment = LineAlignment.View;
        return lr;
    }

    void KivilcimKur()
    {
        var mat = Resources.Load<Material>("Efektler/Malzeme/MetalSparks_Ek");
        var go = new GameObject("Kivilcim");
        go.transform.SetParent(transform, false);
        kivilcim = go.AddComponent<ParticleSystem>();
        kivilcim.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var ana = kivilcim.main;
        ana.loop = true;
        ana.playOnAwake = false;
        ana.startLifetime = new ParticleSystem.MinMaxCurve(0.14f, 0.32f);
        ana.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.8f);
        ana.startSize = new ParticleSystem.MinMaxCurve(0.004f, 0.011f);
        ana.startColor = new ParticleSystem.MinMaxGradient(Color.Lerp(Renk, Color.white, 0.6f), Renk);
        ana.simulationSpace = ParticleSystemSimulationSpace.Local;
        ana.maxParticles = 80;
        ana.gravityModifier = 0.35f;
        ana.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        kivilcimEmisyon = kivilcim.emission;
        kivilcimEmisyon.rateOverTime = 0f;
        var sh = kivilcim.shape;
        sh.shapeType = ParticleSystemShapeType.Box;
        sh.scale = new Vector3(0.3f, 0.08f, 0.08f);
        var r = go.GetComponent<ParticleSystemRenderer>();
        if (mat != null) r.sharedMaterial = mat;
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.velocityScale = 0.03f;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        kivilcim.Play();
    }

    // JeneratorDestegi her kare: eldeki silah, şarj (0-1), jeneratörün dibinde mi
    public void Guncelle(SilahTemel eldeki, float sarj, bool dipte)
    {
        Transform yeni = eldeki != null ? eldeki.transform : null;
        if (yeni != silah) Bagla(yeni);
        hedefGuc = silah != null ? Mathf.Clamp01(sarj) : 0f;
        icerde = dipte;
    }

    // ilk dolum: arklar bir anda sarar, kıvılcım fışkırır, ışık parlar
    public void Patla()
    {
        if (silah == null || !yerelVar) return;
        for (int i = 0; i < ArkSayisi; i++) ArkUret(i, 0.16f, 1f);
        kivilcim.Emit(26);
        isik.intensity = 1.3f;
    }

    void Bagla(Transform yeni)
    {
        silah = yeni;
        yerelVar = false;
        for (int i = 0; i < ArkSayisi; i++) ArkSil(i);
        if (silah == null) { transform.SetParent(null, false); gameObject.SetActive(false); return; }
        gameObject.SetActive(true);
        transform.SetParent(silah, false);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
        transform.localScale = Vector3.one;
        int katman = silah.gameObject.layer;
        foreach (var t in GetComponentsInChildren<Transform>(true)) t.gameObject.layer = katman;
        SinirHesapla();
    }

    // silahın görünen parçalarının yerel kutusu (namlu alevi, kovan, iz gibi efekt parçaları hariç); silah modeli değişebilir diye ara ara yenilenir
    void SinirHesapla()
    {
        sonSinir = Time.time;
        parcalar.Clear();
        bool var = false;
        var b = new Bounds();
        var koseler = new Vector3[8];
        foreach (var r in silah.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled || r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer || r is SkinnedMeshRenderer) continue;
            if (r.transform.IsChildOf(transform)) continue;
            string ad = r.name.ToLowerInvariant();
            if (ad.Contains("kovan") || ad.Contains("ates") || ad.Contains("alev") || ad.Contains("iz") || ad.Contains("yildiz") || ad.Contains("flash")) continue;
            Bounds w = r.bounds;
            // kollar / eldiven (deri kemikli) ve metrelerce sınırı olan efekt parçaları dışarıda: arklar silahın kendisinde gezsin
            if (w.size.sqrMagnitude < 1e-8f || w.size.magnitude > 1.6f) continue;
            parcalar.Add(r);
            Vector3 mn = w.min, mx = w.max;
            koseler[0] = mn; koseler[1] = new Vector3(mx.x, mn.y, mn.z); koseler[2] = new Vector3(mn.x, mx.y, mn.z); koseler[3] = new Vector3(mn.x, mn.y, mx.z);
            koseler[4] = new Vector3(mx.x, mx.y, mn.z); koseler[5] = new Vector3(mx.x, mn.y, mx.z); koseler[6] = new Vector3(mn.x, mx.y, mx.z); koseler[7] = mx;
            for (int i = 0; i < 8; i++)
            {
                Vector3 l = silah.InverseTransformPoint(koseler[i]);
                if (!var) { b = new Bounds(l, Vector3.zero); var = true; } else b.Encapsulate(l);
            }
        }
        yerelVar = var && b.size.magnitude > 0.02f;
        if (!yerelVar) return;
        yerel = b;
        var sh = kivilcim.shape;
        sh.position = b.center;
        sh.scale = b.size;
        isik.transform.localPosition = b.center + Vector3.up * 0.04f;
    }

    bool SilahGorunur()
    {
        if (silah == null || !silah.gameObject.activeInHierarchy) return false;
        foreach (var r in parcalar) if (r != null && r.enabled) return true;
        return false;
    }

    void Update()
    {
        if (silah == null) return;
        if (GameManager.isGamePaused) return;
        if (Time.time - sonSinir > 0.5f) SinirHesapla();
        bool gorunur = yerelVar && SilahGorunur();
        float dt = Time.deltaTime;
        // şarj dolarken yavaş artar, uzaklaşınca kalan süreyle söner
        guc = Mathf.MoveTowards(guc, gorunur ? hedefGuc : 0f, dt * 3f);
        float etkin = guc * (icerde ? 1f : 0.75f);
        // arklar: güç arttıkça daha sık ve daha uzun; güç 0'a inince kalanlar da silinir
        for (int i = 0; i < ArkSayisi; i++)
            if (cekirdek[i].positionCount > 0 && Time.time >= arkBitis[i]) ArkSil(i);
        if (etkin > 0.02f && Time.time - sonArk > Mathf.Lerp(0.22f, 0.05f, etkin))
        {
            sonArk = Time.time;
            for (int i = 0; i < ArkSayisi; i++)
            {
                if (cekirdek[i].positionCount > 0) continue;
                if (Random.value < Mathf.Lerp(0.35f, 0.9f, etkin)) ArkUret(i, Random.Range(0.05f, 0.13f), etkin);
                break;
            }
        }
        // arkların parlaklığı titrer
        float titre = 0.75f + 0.25f * Mathf.PerlinNoise(Time.time * 23f, 0.37f);
        for (int i = 0; i < ArkSayisi; i++)
        {
            if (cekirdek[i].positionCount == 0) continue;
            float kalan = Mathf.Clamp01((arkBitis[i] - Time.time) / 0.06f);
            cekirdek[i].startColor = cekirdek[i].endColor = new Color(0.9f, 0.98f, 1f, 0.95f * kalan * titre);
            hale[i].startColor = hale[i].endColor = new Color(Renk.r, Renk.g, Renk.b, 0.32f * kalan * titre);
        }
        kivilcimEmisyon.rateOverTime = gorunur ? Mathf.Lerp(0f, icerde ? 22f : 12f, etkin) : 0f;
        // eller maviye boyanmasın: ışık hafif, sadece silahın çevresini yalar
        float hedefIsik = gorunur ? etkin * (0.4f + 0.2f * Mathf.PerlinNoise(Time.time * 17f, 0.8f)) : 0f;
        isik.intensity = Mathf.MoveTowards(isik.intensity, hedefIsik, dt * 6f);
    }

    void ArkSil(int i)
    {
        cekirdek[i].positionCount = 0;
        hale[i].positionCount = 0;
    }

    // kutunun iki rastgele yüzünden iki nokta arasında zikzak: 6-9 nokta, ortaya doğru sapma büyür
    void ArkUret(int i, float sure, float etkin)
    {
        if (!yerelVar) return;
        Vector3 a = YuzeyNoktasi(), b = YuzeyNoktasi();
        if ((a - b).sqrMagnitude < 0.0004f) b = YuzeyNoktasi();
        int n = Random.Range(6, 10);
        float sapma = Mathf.Max(0.006f, yerel.size.magnitude * 0.035f);
        Vector3 yon = (b - a).normalized;
        Vector3 dik1 = Vector3.Cross(yon, Vector3.up).normalized;
        if (dik1.sqrMagnitude < 0.1f) dik1 = Vector3.Cross(yon, Vector3.right).normalized;
        Vector3 dik2 = Vector3.Cross(yon, dik1);
        var p = new Vector3[n];
        for (int k = 0; k < n; k++)
        {
            float u = k / (n - 1f);
            float z = Mathf.Sin(u * Mathf.PI);
            p[k] = Vector3.Lerp(a, b, u) + (dik1 * Random.Range(-1f, 1f) + dik2 * Random.Range(-1f, 1f)) * sapma * z;
        }
        cekirdek[i].positionCount = n; cekirdek[i].SetPositions(p);
        hale[i].positionCount = n; hale[i].SetPositions(p);
        cekirdek[i].widthMultiplier = 0.0035f * Mathf.Lerp(0.7f, 1.2f, etkin);
        hale[i].widthMultiplier = 0.014f * Mathf.Lerp(0.7f, 1.2f, etkin);
        arkBitis[i] = Time.time + sure;
    }

    Vector3 YuzeyNoktasi()
    {
        Vector3 mn = yerel.min, mx = yerel.max;
        Vector3 p = new Vector3(Random.Range(mn.x, mx.x), Random.Range(mn.y, mx.y), Random.Range(mn.z, mx.z));
        // bir ekseni yüzeye bas
        int eksen = Random.Range(0, 3);
        bool ust = Random.value > 0.5f;
        if (eksen == 0) p.x = ust ? mx.x : mn.x;
        else if (eksen == 1) p.y = ust ? mx.y : mn.y;
        else p.z = ust ? mx.z : mn.z;
        return p;
    }
}
