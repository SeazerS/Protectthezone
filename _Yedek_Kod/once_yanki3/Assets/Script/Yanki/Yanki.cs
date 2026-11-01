using System.Collections.Generic;
using TMPro;
using UnityEngine;

// tek bir yankı: kaydı hologram asker olarak oynatıyor; kayıttaki atış, şarjör ve bomba anlarını tekrarlıyor
public class Yanki : MonoBehaviour
{
    public static int ToplamIsabet, ToplamOldurme;   // test ve istatistik için

    YankiProtokolu.Kayit kayit;
    GameManager gm;
    float bas, bitis = -1f;
    int kareIndeks, atisIndeks, bombaIndeks, sarjorIndeks;
    Color renk;
    Material malzeme;
    Transform oyuncu;

    // beden: asker modelinin iskeleti, her karede kodla poz veriliyor
    Transform beden, kalca, omurga0, omurga1, omurga2, kafa;
    Transform solKol, solOnKol, solEl, sagKol, sagOnKol, sagEl;
    Transform solUyluk, solBaldir, solAyak, sagUyluk, sagBaldir, sagAyak;
    Transform[] kemikler;
    Quaternion[] dinlenme;
    Vector3 kalcaDinlenme;
    float ayakYuksekligi;

    // silah: oyundaki silah modellerinin hologram kopyası
    Transform silahKok, namlu;
    readonly GameObject[] silahlar = new GameObject[4];
    int aktifSilah = -1;
    static readonly float[] HedefBoy = { 0.88f, 0.95f, 0.28f, 1.15f };   // keleş, pompalı, magnum, sniper (m)

    LineRenderer iz, halka, isin, bag;
    ParticleSystem kivilcim, dagilma;
    Light parlama;
    TextMeshPro etiket;

    float izBitis, sonSes, hedefBitis, yurumeFaz, hiz, tepme, sarjorBitis, firlatmaBas = -10f;
    Vector3 hedefYon, sonKonum, hareketYonu = Vector3.forward;

    static Mesh kure;
    static Material duzMalzeme;

    public bool Aktif => bitis < 0f;
    public bool Rezonans { get; private set; }
    public bool Kayip => kayit.kayip;
    public int Dalga => kayit.dalga;
    public Color Renk => renk;
    public float KalanSure => Mathf.Max(0f, kayit.Sure - (Time.time - bas));
    public float KalanOran => kayit.Sure > 0f ? Mathf.Clamp01(KalanSure / kayit.Sure) : 0f;

    public static Yanki Olustur(YankiProtokolu.Kayit k, GameManager gm)
    {
        var go = new GameObject((k.kayip ? "KayipYanki_Dalga" : "Yanki_Dalga") + (k.dalga + 1));
        if (k.kareler.Count > 0) go.transform.SetPositionAndRotation(k.kareler[0].konum, Quaternion.Euler(0f, k.kareler[0].yaw, 0f));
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
        if (bitis >= 0f) return;
        bitis = Time.time;
        // sönerken bedeninden parçacıklara dağılıyor
        if (dagilma != null) dagilma.Emit(180);
    }

    // kurulum
    void Kur()
    {
        if (kure == null)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            kure = g.GetComponent<MeshFilter>().sharedMesh;
            Destroy(g);
            duzMalzeme = new Material(Shader.Find("Sprites/Default"));
        }
        var kaynak = Resources.Load<Material>("Efektler/Malzeme/YankiHologram");
        malzeme = kaynak != null ? new Material(kaynak) : new Material(duzMalzeme);
        if (malzeme.HasProperty("_Renk")) malzeme.SetColor("_Renk", new Color(renk.r * 1.3f, renk.g * 1.3f, renk.b * 1.3f, 1f));
        else malzeme.color = new Color(renk.r, renk.g, renk.b, 0.5f);

        var fpc = FindObjectOfType<StarterAssets.FirstPersonController>();
        if (fpc != null) oyuncu = fpc.transform;

        BedenKur();
        SilahKur();
        EfektKur();
        sonKonum = transform.position;
    }

    GameObject AskerBul()
    {
        if (gm == null) return null;
        GameObject insansi = null;
        foreach (var s in gm.Stages)
        {
            if (s == null || s.turler == null) continue;
            foreach (var t in s.turler)
            {
                if (t == null || t.prefab == null) continue;
                if (t.prefab.name.StartsWith("Warzombie")) return t.prefab;
                if (insansi == null && t.prefab.TryGetComponent(out Animator a) && a.isHuman) insansi = t.prefab;
            }
        }
        return insansi;
    }

    void BedenKur()
    {
        var asker = AskerBul();
        if (asker == null) return;
        // pasif tutucunun altında kopyala ki zombi davranışları (Awake / OnEnable) hiç çalışmasın
        var tutucu = new GameObject("Tutucu");
        tutucu.SetActive(false);
        var kopya = Instantiate(asker, tutucu.transform);
        var mbs = kopya.GetComponentsInChildren<MonoBehaviour>(true);
        for (int i = mbs.Length - 1; i >= 0; i--) DestroyImmediate(mbs[i]);
        foreach (var c in kopya.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c);
        foreach (var c in kopya.GetComponentsInChildren<UnityEngine.AI.NavMeshAgent>(true)) DestroyImmediate(c);
        foreach (var c in kopya.GetComponentsInChildren<Rigidbody>(true)) DestroyImmediate(c);
        foreach (var c in kopya.GetComponentsInChildren<AudioSource>(true)) DestroyImmediate(c);
        foreach (var c in kopya.GetComponentsInChildren<Animator>(true)) DestroyImmediate(c);
        foreach (var c in kopya.GetComponentsInChildren<ParticleSystem>(true)) if (c != null) DestroyImmediate(c.gameObject);

        beden = kopya.transform;
        beden.SetParent(transform, false);
        beden.localPosition = Vector3.zero;
        beden.localRotation = Quaternion.identity;
        Destroy(tutucu);

        var adlar = new Dictionary<string, Transform>();
        foreach (var t in beden.GetComponentsInChildren<Transform>(true)) adlar[t.name] = t;
        Transform B(string ad) => adlar.TryGetValue("mixamorig:" + ad, out var t) ? t : null;
        kalca = B("Hips"); omurga0 = B("Spine"); omurga1 = B("Spine1"); omurga2 = B("Spine2"); kafa = B("Head");
        solKol = B("LeftArm"); solOnKol = B("LeftForeArm"); solEl = B("LeftHand");
        sagKol = B("RightArm"); sagOnKol = B("RightForeArm"); sagEl = B("RightHand");
        solUyluk = B("LeftUpLeg"); solBaldir = B("LeftLeg"); solAyak = B("LeftFoot");
        sagUyluk = B("RightUpLeg"); sagBaldir = B("RightLeg"); sagAyak = B("RightFoot");
        if (kalca == null || omurga2 == null || kafa == null || sagEl == null || solEl == null || sagAyak == null || solAyak == null)
        {
            Destroy(kopya);
            beden = null;
            return;
        }

        // gerçek boy: kafa 1.68 m'de
        float kafaY = kafa.position.y - transform.position.y;
        if (kafaY > 0.1f) beden.localScale *= 1.68f / kafaY;
        foreach (var r in beden.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var mats = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = malzeme;
            r.sharedMaterials = mats;
            r.updateWhenOffscreen = true;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
        kemikler = beden.GetComponentsInChildren<Transform>(true);
        dinlenme = new Quaternion[kemikler.Length];
        for (int i = 0; i < kemikler.Length; i++) dinlenme[i] = kemikler[i].localRotation;
        kalcaDinlenme = kalca.localPosition;
        ayakYuksekligi = solAyak.position.y - transform.position.y;
    }

    void SilahKur()
    {
        silahKok = new GameObject("Silah").transform;
        silahKok.SetParent(transform, false);
        silahKok.localPosition = new Vector3(0.15f, 1.3f, 0.35f);
        namlu = new GameObject("Namlu").transform;
        namlu.SetParent(silahKok, false);
        if (gm == null) return;
        Transform kamera = gm.benimCam != null ? gm.benimCam.transform : null;
        for (int i = 0; i < silahlar.Length && i < gm.Weapons.Length; i++)
        {
            var w = gm.Weapons[i];
            if (w == null) continue;
            Transform referans = kamera != null && w.transform.IsChildOf(kamera) ? kamera : w.transform;
            var model = new GameObject("Model" + i);
            var ic = new GameObject("Ic").transform;
            ic.SetParent(model.transform, false);
            Bounds sinir = new Bounds();
            bool var_ = false;
            foreach (var r in w.GetComponentsInChildren<MeshRenderer>(true))
            {
                string ad = r.name.ToLowerInvariant();
                if (ad.Contains("kovan") || ad.Contains("shell") || ad.Contains("mermi") || ad.Contains("muzzle") || ad.Contains("efekt")) continue;
                if (!r.TryGetComponent(out MeshFilter mf) || mf.sharedMesh == null) continue;
                Matrix4x4 m = referans.worldToLocalMatrix * r.transform.localToWorldMatrix;
                var p = new GameObject(r.name);
                p.transform.SetParent(ic, false);
                p.transform.localPosition = m.GetColumn(3);
                p.transform.localRotation = m.rotation;
                p.transform.localScale = m.lossyScale;
                p.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                var pr = p.AddComponent<MeshRenderer>();
                pr.sharedMaterial = malzeme;
                pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                pr.receiveShadows = false;
                Bounds b = mf.sharedMesh.bounds;
                for (int k = 0; k < 8; k++)
                {
                    Vector3 kose = b.center + Vector3.Scale(b.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1));
                    Vector3 d = m.MultiplyPoint3x4(kose);
                    if (!var_) { sinir = new Bounds(d, Vector3.zero); var_ = true; } else sinir.Encapsulate(d);
                }
            }
            if (!var_) { Destroy(model); continue; }
            // gerçek boya getir, ortası silah kökünde
            ic.localPosition = -sinir.center;
            model.transform.SetParent(silahKok, false);
            model.transform.localScale = Vector3.one * (HedefBoy[Mathf.Min(i, 3)] / Mathf.Max(0.05f, sinir.size.z));
            model.SetActive(false);
            silahlar[i] = model;
        }
    }

    void EfektKur()
    {
        iz = Cizgi("Iz", 0.035f, 0.01f, true);
        iz.positionCount = 2;
        iz.enabled = false;

        halka = Cizgi("Halka", 0.03f, 0.03f, false);
        halka.loop = true;
        halka.positionCount = 32;
        for (int i = 0; i < 32; i++)
        {
            float a = i / 32f * Mathf.PI * 2f;
            halka.SetPosition(i, new Vector3(Mathf.Cos(a) * 0.55f, 0.04f, Mathf.Sin(a) * 0.55f));
        }

        // jeneratörden gelen projeksiyon ışını ve rezonans bağı
        isin = Cizgi("Isin", 0.015f, 0.05f, true);
        isin.positionCount = 2;
        bag = Cizgi("Bag", 0.05f, 0.02f, true);
        bag.positionCount = 2;
        bag.enabled = false;

        kivilcim = Parcacik("Kivilcim", 0.15f, 0.35f, 2f, 6f, 0.03f, 0.08f, false);
        // sönme parçacıkları beden boyunca (zombi mesh'i okunabilir değil, kutudan çıkıyor)
        dagilma = Parcacik("Dagilma", 0.6f, 1.4f, 0.2f, 1.2f, 0.02f, 0.06f, true);
        dagilma.transform.localPosition = new Vector3(0f, 0.9f, 0f);
        var sekil = dagilma.shape;
        sekil.shapeType = ParticleSystemShapeType.Box;
        sekil.scale = new Vector3(0.5f, 1.7f, 0.3f);
        var ana = dagilma.main;
        ana.gravityModifier = -0.15f;

        parlama = new GameObject("Parlama").AddComponent<Light>();
        parlama.transform.SetParent(namlu, false);
        parlama.type = LightType.Point;
        parlama.color = renk;
        parlama.range = 4f;
        parlama.intensity = 0f;
        parlama.shadows = LightShadows.None;

        var ego = new GameObject("Etiket");
        ego.transform.SetParent(transform, false);
        ego.transform.localPosition = new Vector3(0f, 2.1f, 0f);
        etiket = ego.AddComponent<TextMeshPro>();
        if (gm != null && gm.EnemyCounter != null) etiket.font = gm.EnemyCounter.font;
        etiket.fontSize = 1.8f;
        etiket.characterSpacing = 6f;
        etiket.alignment = TextAlignmentOptions.Center;
        etiket.enableWordWrapping = false;
        etiket.rectTransform.sizeDelta = new Vector2(6f, 1f);
    }

    LineRenderer Cizgi(string ad, float bas, float son, bool dunya)
    {
        var g = new GameObject(ad);
        g.transform.SetParent(transform, false);
        var lr = g.AddComponent<LineRenderer>();
        lr.sharedMaterial = duzMalzeme;
        lr.useWorldSpace = dunya;
        lr.startWidth = bas;
        lr.endWidth = son;
        lr.startColor = lr.endColor = new Color(renk.r, renk.g, renk.b, 0.85f);
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        return lr;
    }

    ParticleSystem Parcacik(string ad, float omur0, float omur1, float hiz0, float hiz1, float boy0, float boy1, bool cokluk)
    {
        var g = new GameObject(ad);
        g.transform.SetParent(transform, false);
        var ps = g.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var ana = ps.main;
        ana.duration = 1f;
        ana.loop = false;
        ana.playOnAwake = false;
        ana.startLifetime = new ParticleSystem.MinMaxCurve(omur0, omur1);
        ana.startSpeed = new ParticleSystem.MinMaxCurve(hiz0, hiz1);
        ana.startSize = new ParticleSystem.MinMaxCurve(boy0, boy1);
        ana.startColor = new Color(renk.r, renk.g, renk.b, 1f);
        ana.simulationSpace = ParticleSystemSimulationSpace.World;
        ana.maxParticles = cokluk ? 400 : 200;
        var em = ps.emission;
        em.enabled = false;
        var sekil = ps.shape;
        sekil.shapeType = ParticleSystemShapeType.Sphere;
        sekil.radius = 0.08f;
        var renkOmur = ps.colorOverLifetime;
        renkOmur.enabled = true;
        var gr = new Gradient();
        gr.SetKeys(new[] { new GradientColorKey(renk, 0f), new GradientColorKey(renk, 1f) },
                   new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        renkOmur.color = gr;
        var pr = g.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = duzMalzeme;
        pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return ps;
    }

    // oynatma
    void Update()
    {
        float t = Time.time - bas;
        if (Aktif && t > kayit.Sure + 0.2f) Son();
        float sonum = Aktif ? 1f : Mathf.Clamp01(1f - (Time.time - bitis) / 0.9f);
        if (!Aktif && sonum <= 0f && Time.time - bitis > 1.6f) { Destroy(gameObject); return; }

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
        SilahSec(a.silah);

        // hız ve hareket yönü (yan yürürken bacaklar da yana adım atsın)
        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        Vector3 fark = konum - sonKonum;
        fark.y = 0f;
        sonKonum = konum;
        float anlik = fark.magnitude / dt;
        hiz = Mathf.Lerp(hiz, Mathf.Min(anlik, 9f), 1f - Mathf.Exp(-dt * 8f));
        if (anlik > 0.3f) hareketYonu = Vector3.Slerp(hareketYonu, fark.normalized, 1f - Mathf.Exp(-dt * 10f));
        yurumeFaz += dt * (2.2f + hiz * 1.5f);

        // kayıttaki olaylar
        if (Aktif)
        {
            while (atisIndeks < kayit.atislar.Count && kayit.atislar[atisIndeks].t <= t) Ates(kayit.atislar[atisIndeks++]);
            while (sarjorIndeks < kayit.sarjorlar.Count && kayit.sarjorlar[sarjorIndeks] <= t) { sarjorIndeks++; sarjorBitis = Time.time + 1.4f; }
            while (bombaIndeks < kayit.bombalar.Count && kayit.bombalar[bombaIndeks].t <= t) BombaAt(kayit.bombalar[bombaIndeks++]);
        }

        // rezonans: oyuncu yankısının dibinde savaşıyor
        Vector3 oyuncuKonum = oyuncu != null ? oyuncu.position : new Vector3(9999f, 0f, 0f);
        Vector3 ofark = oyuncuKonum - konum;
        ofark.y = 0f;
        Rezonans = Aktif && !GameManager.isGamePaused && ofark.magnitude < YankiProtokolu.RezonansMesafesi;

        float guc = YankiProtokolu.Guc();
        float zayiflik = Mathf.InverseLerp(1f, 0.55f, guc);
        float belirme = Aktif ? Mathf.Clamp01(t / 0.9f) * 2.4f : sonum * 2.4f;
        malzeme.SetFloat("_TabanY", konum.y);
        malzeme.SetFloat("_Belirme", belirme);
        malzeme.SetFloat("_Titreme", Mathf.Lerp(0.1f, 0.55f, zayiflik));
        malzeme.SetFloat("_Bozulma", Mathf.Lerp(0.12f, 0.9f, zayiflik) + (Rezonans ? 0f : 0.05f));
        malzeme.SetFloat("_Alfa", (Rezonans ? 0.8f : 0.6f) * sonum);

        tepme = Mathf.MoveTowards(tepme, 0f, dt * 9f);
        if (iz.enabled && Time.time > izBitis) iz.enabled = false;
        parlama.intensity = Mathf.MoveTowards(parlama.intensity, 0f, dt * 60f);
        Color rc = Rezonans ? Color.Lerp(renk, Color.white, 0.45f) : renk;
        halka.startColor = halka.endColor = new Color(rc.r, rc.g, rc.b, (Rezonans ? 0.9f : 0.55f) * sonum * Mathf.Clamp01(t / 0.9f));
        etiket.text = Rezonans ? "REZONANS" : (kayit.kayip ? "KAYIP YANKI" : "YANKI - DALGA " + (kayit.dalga + 1));
        etiket.color = new Color(rc.r, rc.g, rc.b, 0.9f * sonum);

        IsinGuncelle(guc, sonum);
        bag.enabled = Rezonans;
        if (Rezonans)
        {
            bag.SetPosition(0, konum + Vector3.up * 1.2f);
            bag.SetPosition(1, oyuncuKonum + Vector3.up * 0.1f);
            float nabiz = 0.45f + 0.35f * Mathf.Abs(Mathf.Sin(Time.time * 6f));
            bag.startColor = new Color(rc.r, rc.g, rc.b, nabiz);
            bag.endColor = new Color(rc.r, rc.g, rc.b, 0.1f);
        }
    }

    // en yakın savunma noktası yankıyı yansıtıyor: jeneratör zayıfsa ışın da kesik kesik
    void IsinGuncelle(float guc, float sonum)
    {
        SavunmaNoktasi en = null;
        float enUz = float.MaxValue;
        foreach (var s in SavunmaNoktasi.Hepsi)
        {
            if (s == null) continue;
            float d = (s.transform.position - transform.position).sqrMagnitude;
            if (d < enUz) { enUz = d; en = s; }
        }
        isin.enabled = en != null && sonum > 0f;
        if (!isin.enabled) return;
        Bounds sb = en.GovdeSiniri;
        isin.SetPosition(0, new Vector3(sb.center.x, sb.max.y + 0.1f, sb.center.z));
        isin.SetPosition(1, transform.position + Vector3.up * 1.4f);
        float kesik = Random.value < Mathf.Lerp(0.02f, 0.35f, Mathf.InverseLerp(1f, 0.55f, guc)) ? 0f : 1f;
        float alfa = 0.16f * sonum * kesik * (Rezonans ? 1.6f : 1f);
        isin.startColor = new Color(renk.r, renk.g, renk.b, alfa * 0.6f);
        isin.endColor = new Color(renk.r, renk.g, renk.b, alfa);
    }

    void SilahSec(int i)
    {
        if (i == aktifSilah) return;
        aktifSilah = i;
        for (int k = 0; k < silahlar.Length; k++) if (silahlar[k] != null) silahlar[k].SetActive(k == i);
        float boy = HedefBoy[Mathf.Clamp(i, 0, 3)];
        namlu.localPosition = new Vector3(0f, 0.02f, boy * 0.5f);
    }

    // poz (kemikler)
    void LateUpdate()
    {
        var kam = Camera.main;
        if (kam != null) etiket.transform.rotation = Quaternion.LookRotation(etiket.transform.position - kam.transform.position);

        var k = kayit.kareler;
        if (k.Count == 0) return;
        var a = k[kareIndeks];
        var b = k[Mathf.Min(kareIndeks + 1, k.Count - 1)];
        float pitch = Mathf.Lerp(a.pitch, b.pitch, b.t > a.t ? Mathf.Clamp01((Time.time - bas - a.t) / (b.t - a.t)) : 0f);
        Vector3 bakis = Quaternion.Euler(-pitch, transform.eulerAngles.y, 0f) * Vector3.forward;
        Vector3 nisan = Time.time < hedefBitis ? hedefYon : bakis;
        bool firlatiyor = Time.time - firlatmaBas < 0.55f;
        bool sarjor = Time.time < sarjorBitis;
        bool tabanca = aktifSilah == 2;

        if (beden == null) { SilahYerlestir(transform.position + Vector3.up * 1.35f + transform.right * 0.15f, nisan, sarjor); return; }

        for (int i = 0; i < kemikler.Length; i++) kemikler[i].localRotation = dinlenme[i];
        float yuru = Mathf.Clamp01(hiz / 3f);
        float s = Mathf.Sin(yurumeFaz);
        kalca.localPosition = kalcaDinlenme;
        kalca.position += Vector3.down * (0.03f + 0.035f * yuru * Mathf.Abs(s));

        // bacaklar: adım noktalarına iki kemikli IK, tüfekte sol ayak biraz önde
        Vector3 ileri = transform.forward, sag = transform.right;
        for (int taraf = -1; taraf <= 1; taraf += 2)
        {
            float faz = yurumeFaz + (taraf > 0 ? Mathf.PI : 0f);
            float adim = Mathf.Clamp(hiz * 0.12f, 0f, 0.45f);
            Vector3 taban = transform.position + sag * taraf * 0.12f + ileri * (tabanca ? 0f : -taraf * 0.08f);
            Vector3 hedef = taban + hareketYonu * Mathf.Sin(faz) * adim;
            hedef.y = transform.position.y + ayakYuksekligi + Mathf.Max(0f, Mathf.Cos(faz)) * Mathf.Min(0.15f, adim * 0.5f);
            if (taraf < 0) IK(solUyluk, solBaldir, solAyak, hedef, ileri + hareketYonu * 0.3f);
            else IK(sagUyluk, sagBaldir, sagAyak, hedef, ileri + hareketYonu * 0.3f);
        }

        // gövde: bakış eğimi omurgaya dağılıyor, tüfekte nişan duruşu için gövde sağa dönük, koşarken öne eğik
        float egim = Mathf.Asin(Mathf.Clamp(nisan.y, -1f, 1f)) * Mathf.Rad2Deg;
        float kosu = Mathf.Clamp01((hiz - 3f) / 4f) * 10f;
        float donus = Vector3.SignedAngle(ileri, Vector3.ProjectOnPlane(nisan, Vector3.up), Vector3.up);
        float durus = tabanca ? 8f : 32f;
        float burgu = Mathf.Clamp(donus, -45f, 45f) + durus;
        Egil(omurga0, 0.25f, burgu, -egim + kosu, sag);
        Egil(omurga1, 0.35f, burgu, -egim + kosu, sag);
        Egil(omurga2, 0.4f, burgu, -egim + kosu, sag);
        // kafa nişan yönüne bakıyor: gövdenin duruş dönüşünü geri al
        kafa.rotation = Quaternion.AngleAxis(-durus, Vector3.up) * Quaternion.AngleAxis(-egim * 0.25f, sag) * kafa.rotation;

        // silah: dipçik sağ omuzda (tabancada iki elle önde), namlu nişan yönünde
        Quaternion yon = Quaternion.LookRotation(nisan, Vector3.up);
        float boy = HedefBoy[Mathf.Clamp(aktifSilah, 0, 3)];
        Vector3 omuz = sagKol.position;
        Vector3 silahYeri = tabanca
            ? (solKol.position + sagKol.position) * 0.5f + yon * new Vector3(0f, -0.06f, 0.42f)
            : omuz + yon * new Vector3(-0.07f, -0.05f, boy * 0.5f - 0.06f);
        silahKok.gameObject.SetActive(!firlatiyor);
        SilahYerlestir(silahYeri, nisan, sarjor);

        // kollar
        Vector3 sagHedef = silahKok.position + silahKok.rotation * new Vector3(0f, -0.04f, tabanca ? -0.06f : -0.2f * boy);
        Vector3 solHedef = silahKok.position + silahKok.rotation * (tabanca ? new Vector3(-0.025f, -0.05f, -0.07f) : new Vector3(0f, -0.05f, 0.14f * boy));
        if (sarjor) solHedef = silahKok.position + silahKok.rotation * new Vector3(0f, -0.13f, 0.03f + 0.03f * Mathf.Sin(Time.time * 9f));
        if (firlatiyor)
        {
            // bomba atışı: kol arkadan öne savruluyor
            float f = Mathf.Clamp01((Time.time - firlatmaBas) / 0.45f);
            sagHedef = omuz + transform.rotation * new Vector3(0.05f, 0.2f - 0.45f * f, -0.25f + 0.75f * f);
            solHedef = solKol.position + transform.rotation * new Vector3(0.15f, -0.2f, 0.35f);
        }
        IK(sagKol, sagOnKol, sagEl, sagHedef, -transform.up + sag * 0.6f - ileri * 0.2f);
        IK(solKol, solOnKol, solEl, solHedef, -transform.up - sag * 0.5f);
    }

    static void Egil(Transform kemik, float pay, float burgu, float egim, Vector3 sag)
    {
        if (kemik == null) return;
        kemik.rotation = Quaternion.AngleAxis(burgu * pay, Vector3.up) * Quaternion.AngleAxis(egim * pay * 0.8f, sag) * kemik.rotation;
    }

    void SilahYerlestir(Vector3 yer, Vector3 nisan, bool sarjor)
    {
        Quaternion yon = Quaternion.LookRotation(nisan, Vector3.up);
        if (sarjor) yon *= Quaternion.Euler(35f, 0f, 25f);
        yon *= Quaternion.Euler(-6f * tepme, 0f, 0f);
        silahKok.SetPositionAndRotation(yer - yon * Vector3.forward * (0.05f * tepme + (sarjor ? 0.12f : 0f)), yon);
    }

    // iki kemikli IK: üst kemik dirseğe, alt kemik uca baksın
    static void IK(Transform ust, Transform alt, Transform uc, Vector3 hedef, Vector3 dirsekYonu)
    {
        if (ust == null || alt == null || uc == null) return;
        float a = (alt.position - ust.position).magnitude;
        float b = (uc.position - alt.position).magnitude;
        Vector3 kok = ust.position;
        Vector3 h = hedef - kok;
        float d = Mathf.Clamp(h.magnitude, 0.01f, a + b - 0.002f);
        Vector3 yon = h.sqrMagnitude > 1e-6f ? h.normalized : Vector3.down;
        float x = (a * a - b * b + d * d) / (2f * d);
        float y = Mathf.Sqrt(Mathf.Max(0f, a * a - x * x));
        Vector3 dik = Vector3.ProjectOnPlane(dirsekYonu, yon);
        dik = dik.sqrMagnitude > 1e-6f ? dik.normalized : Vector3.Cross(yon, Vector3.right).normalized;
        Vector3 dirsek = kok + yon * x + dik * y;
        ust.rotation = Quaternion.FromToRotation(alt.position - kok, dirsek - kok) * ust.rotation;
        alt.rotation = Quaternion.FromToRotation(uc.position - alt.position, kok + yon * d - alt.position) * alt.rotation;
    }

    // savaş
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
            hedef.EnemyHeal(a.hasar * sacma * HasarCarpani());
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
        tepme = 1f;
        iz.SetPosition(0, namlu.position);
        iz.SetPosition(1, son);
        iz.enabled = true;
        izBitis = Time.time + 0.05f;
        parlama.intensity = 3f;
        AtesSesi(a);
    }

    float HasarCarpani() => YankiProtokolu.HasarCarpani * YankiProtokolu.Guc() * (Rezonans ? YankiProtokolu.RezonansCarpani : 1f);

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

    // kayıttaki bomba: aynı yerden aynı hızla hologram bomba
    void BombaAt(YankiProtokolu.Bomba b)
    {
        firlatmaBas = Time.time;
        var go = new GameObject("YankiBombasi");
        go.transform.position = b.konum;
        var hb = go.AddComponent<HoloBomba>();
        hb.Baslat(this, b.hiz, malzeme, renk);
    }

    // hologram bomba: atılan bombanın yankısı, 2 sn sonra patlıyor
    class HoloBomba : MonoBehaviour
    {
        Yanki sahip;
        Vector3 hiz;
        float dogum;
        bool patladi;
        Transform govde, dalga;
        Material dalgaMalzeme;
        Light isik;
        Color renk;
        LineRenderer halka;
        ParticleSystem parca;

        public void Baslat(Yanki y, Vector3 v, Material m, Color c)
        {
            sahip = y; hiz = v; renk = c; dogum = Time.time;
            // yankının malzemesi belirme yüksekliğiyle kırpılıyor, bombanınki ayrı
            var bm = new Material(m);
            bm.SetFloat("_Belirme", 1000f);
            bm.SetFloat("_TabanY", -1000f);
            govde = Parca(bm, 0.12f);
            dalgaMalzeme = new Material(bm);
            dalga = Parca(dalgaMalzeme, 0.5f);
            dalga.gameObject.SetActive(false);
            isik = gameObject.AddComponent<Light>();
            isik.type = LightType.Point;
            isik.color = c;
            isik.range = 10f;
            isik.intensity = 0f;
            isik.shadows = LightShadows.None;
            // havada görünsün diye kısa iz
            var iz = govde.gameObject.AddComponent<TrailRenderer>();
            iz.sharedMaterial = duzMalzeme;
            iz.time = 0.25f;
            iz.startWidth = 0.08f;
            iz.endWidth = 0f;
            iz.startColor = new Color(c.r, c.g, c.b, 0.8f);
            iz.endColor = new Color(c.r, c.g, c.b, 0f);
            iz.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            parca = y.Parcacik("Patlama", 0.3f, 0.8f, 4f, 10f, 0.05f, 0.14f, true);
            parca.transform.SetParent(transform, false);
        }

        Transform Parca(Material m, float boy)
        {
            var g = new GameObject("Parca");
            g.transform.SetParent(transform, false);
            g.transform.localScale = Vector3.one * boy;
            g.AddComponent<MeshFilter>().sharedMesh = kure;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g.transform;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (!patladi)
            {
                hiz += Physics.gravity * dt;
                hiz *= 1f - 0.05f * dt;
                Vector3 adim = hiz * dt;
                if (adim.sqrMagnitude > 1e-8f && Physics.Raycast(transform.position, adim.normalized, out RaycastHit h, adim.magnitude + 0.06f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && h.collider.GetComponentInParent<Dusman>() == null)
                {
                    transform.position = h.point + h.normal * 0.06f;
                    hiz = Vector3.Reflect(hiz, h.normal) * 0.3f;
                }
                else transform.position += adim;
                if (Time.time - dogum > 2f) Patla();
                return;
            }
            float t = (Time.time - dogum - 2f) / 0.45f;
            float u = Mathf.Clamp01(t);
            dalga.localScale = Vector3.one * Mathf.Lerp(0.5f, 10f, u);
            dalgaMalzeme.SetFloat("_Alfa", 0.9f * (1f - u));
            // yerde 5 m'ye açılan şok halkası
            float r = Mathf.Lerp(0.3f, 5f, 1f - (1f - u) * (1f - u));
            for (int i = 0; i < halka.positionCount; i++)
            {
                float a = i / (float)halka.positionCount * Mathf.PI * 2f;
                halka.SetPosition(i, new Vector3(Mathf.Cos(a) * r, 0.06f, Mathf.Sin(a) * r));
            }
            halka.startColor = halka.endColor = new Color(renk.r, renk.g, renk.b, 0.9f * (1f - u));
            isik.intensity = Mathf.MoveTowards(isik.intensity, 0f, dt * 25f);
            if (t > 1.6f) Destroy(gameObject);
        }

        void Patla()
        {
            patladi = true;
            govde.gameObject.SetActive(false);
            dalga.gameObject.SetActive(true);
            isik.intensity = 6f;
            parca.transform.position = transform.position;
            parca.Emit(90);
            var hg = new GameObject("Halka");
            hg.transform.SetParent(transform, false);
            if (Physics.Raycast(transform.position + Vector3.up * 0.5f, Vector3.down, out RaycastHit zemin, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                hg.transform.position = zemin.point;
            halka = hg.AddComponent<LineRenderer>();
            halka.sharedMaterial = duzMalzeme;
            halka.useWorldSpace = false;
            halka.loop = true;
            halka.positionCount = 40;
            halka.startWidth = halka.endWidth = 0.14f;
            halka.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            float carpan = sahip != null ? sahip.HasarCarpani() / YankiProtokolu.HasarCarpani : 1f;
            foreach (var d in Dusman.Hepsi.ToArray())
            {
                if (d == null || d.OlduMu) continue;
                if (Vector3.Distance(d.transform.position + Vector3.up * 0.8f, transform.position) > 5f) continue;
                // gerçek bomba sıradan zombiyi tek seferde öldürür; yankı bombası biraz daha zayıf
                d.EnemyHeal((d.bombaHasari > 0f ? d.bombaHasari * 0.5f : 170f) * carpan);
                ToplamIsabet++;
                if (d.OlduMu) ToplamOldurme++;
            }
            var k = SesKutuphanesi.Al();
            if (k != null) SesCalar.Cal(k.bombaPatlamasi, transform.position, 0.45f, 0.72f, 0.8f, 5f, 80f);
        }
    }
}
