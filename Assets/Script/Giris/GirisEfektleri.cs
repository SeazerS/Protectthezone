using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

// giriş sahnesinin ışıkları ve olayları: ateş, fişek, projektör, patlama, şimşek, lamba söndürme
public class GirisEfektleri
{
    GirisPlani plan;
    GirisVarliklari v;
    GeceGunduzSistemi gun;
    Transform kok;
    Material dumanMalzemesi;
    // duman dokusu kare kare bir sayfa: prefabdaki ayarla oynatılmazsa parçacık başına benek benek çiziliyor
    ParticleSystem dumanOrnegi;
    // patlayınca: konum, öldürme yarıçapı, itme gücü
    public Action<Vector3, float, float> patladi;
    // kamera sarsıntısı isteği (yönetmen titremeye katıyor)
    public float Sarsinti { get; private set; }

    class CanliIsik
    {
        public GirisPlani.Isik p;
        public Light l;
        public GameObject alev, duman;
        public float tohum;
        public bool yandi;
    }

    class Patlayan
    {
        public GirisPlani.Olay o;
        public GameObject efekt;
        public Light isik;
        public bool oldu;
    }

    class Lamba
    {
        public SokakLambasi s;
        public float olum = float.MaxValue;
        public bool patlar, patladi;
    }

    readonly List<CanliIsik> isiklar = new List<CanliIsik>();
    readonly List<Patlayan> patlamalar = new List<Patlayan>();
    readonly List<Lamba> lambalar = new List<Lamba>();
    readonly List<GameObject> uyariLambalari = new List<GameObject>();
    readonly List<AudioSource> sesler = new List<AudioSource>();
    readonly List<GameObject> isinma = new List<GameObject>();
    float simsek;

    public GirisEfektleri(GirisPlani p)
    {
        plan = p;
        v = GirisVarliklari.Al();
        gun = Object.FindObjectOfType<GeceGunduzSistemi>();
        kok = new GameObject("GirisEfektleri").transform;

        // duman için patlamanın koyu duman malzemesi (paketteki duman prefabları URP'de kare çiziliyor)
        if (v != null && v.patlama != null)
            foreach (ParticleSystemRenderer r in v.patlama.GetComponentsInChildren<ParticleSystemRenderer>(true))
                if (r.name.Contains("Smoke") && r.sharedMaterial != null)
                {
                    dumanMalzemesi = r.sharedMaterial;
                    dumanOrnegi = r.GetComponent<ParticleSystem>();
                    break;
                }

        foreach (SokakLambasi s in Object.FindObjectsOfType<SokakLambasi>()) lambalar.Add(new Lamba { s = s });

        foreach (GirisPlani.Isik i in plan.isiklar) isiklar.Add(new CanliIsik { p = i, tohum = UnityEngine.Random.value * 50f });
        foreach (GirisPlani.Olay o in plan.olaylar)
        {
            if (o.tur == GirisPlani.OlayTuru.Patlama || o.tur == GirisPlani.OlayTuru.ElektrikPatlamasi)
                patlamalar.Add(new Patlayan { o = o, efekt = PatlamaHazirla(o) });
            else if (o.tur == GirisPlani.OlayTuru.LambaPatlat)
            {
                Lamba l = EnYakinLamba(o.konum, 9f);
                if (l != null)
                {
                    l.olum = o.an;
                    l.patlar = true;
                }
            }
        }

        // ses kliplerini şimdiden yükle, ilk patlamada takılmasın
        var k = SesKutuphanesi.Al();
        if (k != null)
        {
            Yukle(k.bombaPatlamasi);
            Yukle(k.elektrikCarpmasi);
        }
    }

    static void Yukle(AudioClip[] klipler)
    {
        if (klipler == null) return;
        foreach (AudioClip c in klipler) if (c != null) c.LoadAudioData();
    }

    Lamba EnYakinLamba(Vector3 p, float azami)
    {
        Lamba en = null;
        float d = azami * azami;
        foreach (Lamba l in lambalar)
        {
            if (l.s == null) continue;
            float u = (LambaNoktasi(l.s) - p).sqrMagnitude;
            if (u < d) { d = u; en = l; }
        }
        return en;
    }

    static Vector3 LambaNoktasi(SokakLambasi s)
    {
        return s.isiklar.Length > 0 && s.isiklar[0] != null ? s.isiklar[0].transform.position : s.transform.position;
    }

    // ilk karelerde (ekran siyahken) efektler kameranın önünde bir kez çizilsin: shader derlemesi oyun sırasında takılmasın
    public void Isindir(Camera kamera)
    {
        Vector3 on = kamera.transform.position + kamera.transform.forward * 6f;
        GameObject[] hepsi = { v != null ? v.patlama : null, v != null ? v.buyukAlev : null, v != null ? v.ortaAlev : null, v != null ? v.kucukAlev : null, v != null ? v.kivilcim : null };
        foreach (GameObject pf in hepsi)
        {
            if (pf == null) continue;
            GameObject g = Object.Instantiate(pf, on, pf.transform.rotation, kok);
            Sessiz(g);
            isinma.Add(g);
        }
        if (dumanMalzemesi != null) isinma.Add(Duman(on, 1f, Color.gray));
    }

    public void IsinmaBitti()
    {
        foreach (GameObject g in isinma) if (g != null) Object.Destroy(g);
        isinma.Clear();
    }

    static void Sessiz(GameObject g)
    {
        foreach (AudioSource a in g.GetComponentsInChildren<AudioSource>(true)) a.enabled = false;
    }

    GameObject PatlamaHazirla(GirisPlani.Olay o)
    {
        if (v == null || v.patlama == null) return null;
        GameObject g = Object.Instantiate(v.patlama, o.konum, Quaternion.identity, kok);
        g.transform.localScale *= o.guc;
        Sessiz(g);
        bool elektrik = o.tur == GirisPlani.OlayTuru.ElektrikPatlamasi;
        foreach (ParticleSystem ps in g.GetComponentsInChildren<ParticleSystem>(true))
        {
            var m = ps.main;
            m.playOnAwake = false;
            m.loop = false;
            // kökteki sistem ateş topunun kendisi
            bool atesTopu = ps.gameObject == g;
            // URP'de bozulma malzemesi soluk bir kubbe gibi çiziliyor; elektrikte ateş topu ve duman yok, sadece kıvılcım
            if (ps.name.Contains("Shockwave") || (elektrik && (atesTopu || ps.name.Contains("Smoke"))))
            {
                ps.GetComponent<ParticleSystemRenderer>().enabled = false;
                continue;
            }
            if (atesTopu || ps.name.Contains("Embers"))
                m.startColor = elektrik ? new Color(0.55f, 0.8f, 1f) : new Color(1f, 0.72f, 0.5f);
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        g.SetActive(false);
        return g;
    }

    GameObject Alev(GameObject pf, Vector3 p, float olcek, Color renk)
    {
        if (pf == null) return null;
        // prefabın kendi dönüşü: sıfırlanırsa alev yukarı değil yana, havaya akar
        GameObject g = Object.Instantiate(pf, p, pf.transform.rotation, kok);
        g.transform.localScale *= olcek;
        Sessiz(g);
        if (renk != Color.white)
            foreach (ParticleSystem ps in g.GetComponentsInChildren<ParticleSystem>(true))
            {
                var m = ps.main;
                m.startColor = renk;
            }
        foreach (ParticleSystem ps in g.GetComponentsInChildren<ParticleSystem>(true)) ps.Play();
        return g;
    }

    // ateşin oturacağı yüzey: yer ya da araba tavanı (zombiler ve tetikleyiciler sayılmaz)
    static Vector3 Zemine(Vector3 p)
    {
        Vector3 sonuc = p;
        float en = float.MaxValue;
        foreach (RaycastHit h in Physics.RaycastAll(p + Vector3.up * 2.5f, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (h.distance >= en || h.collider.GetComponentInParent<GirisAktor>() != null) continue;
            en = h.distance;
            sonuc = h.point;
        }
        return sonuc;
    }

    GameObject Duman(Vector3 p, float olcek, Color renk)
    {
        if (dumanMalzemesi == null) return null;
        var g = new GameObject("GirisDuman");
        g.transform.SetParent(kok, false);
        g.transform.position = p;
        g.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
        var ps = g.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = ps.main;
        m.duration = 10f;
        m.loop = true;
        m.startLifetime = new ParticleSystem.MinMaxCurve(5f, 7f);
        m.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
        m.startSize = new ParticleSystem.MinMaxCurve(1.2f * olcek, 2.4f * olcek);
        m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        m.startColor = renk;
        m.simulationSpace = ParticleSystemSimulationSpace.World;
        m.maxParticles = 80;
        m.prewarm = true;
        var e = ps.emission;
        e.rateOverTime = 7f;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 10f;
        sh.radius = 0.35f * olcek;
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
        vel.y = new ParticleSystem.MinMaxCurve(0.6f, 1.0f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
        var boy = ps.sizeOverLifetime;
        boy.enabled = true;
        boy.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.4f));
        var renkler = ps.colorOverLifetime;
        renkler.enabled = true;
        var gr = new Gradient();
        gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                   new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.55f, 0.15f), new GradientAlphaKey(0.3f, 0.6f), new GradientAlphaKey(0f, 1f) });
        renkler.color = gr;
        var don = ps.rotationOverLifetime;
        don.enabled = true;
        don.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
        if (dumanOrnegi != null && dumanOrnegi.textureSheetAnimation.enabled)
        {
            var o = dumanOrnegi.textureSheetAnimation;
            var sayfa = ps.textureSheetAnimation;
            sayfa.enabled = true;
            sayfa.mode = o.mode;
            sayfa.numTilesX = o.numTilesX;
            sayfa.numTilesY = o.numTilesY;
            sayfa.animation = o.animation;
            sayfa.frameOverTime = o.frameOverTime;
            sayfa.startFrame = o.startFrame;
            sayfa.cycleCount = o.cycleCount;
        }
        var r = g.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = dumanMalzemesi;
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();
        return g;
    }

    Light YeniIsik(string ad, LightType tur, Vector3 p, Color renk, float menzil)
    {
        var l = new GameObject(ad).AddComponent<Light>();
        l.transform.SetParent(kok, false);
        l.transform.position = p;
        l.type = tur;
        l.color = renk;
        l.range = menzil;
        l.intensity = 0f;
        l.shadows = LightShadows.None;
        return l;
    }

    static float Gurultu(float tohum, float x) => Mathf.PerlinNoise(tohum * 7.31f, x);

    // ---------------------------------------------------------------- her kare
    public void Guncelle(float zaman, float dt)
    {
        Sarsinti = 0f;
        foreach (CanliIsik c in isiklar) IsikGuncelle(c, zaman);
        foreach (Patlayan p in patlamalar) PatlamaGuncelle(p, zaman);
        LambalariGuncelle(zaman);
        KivilcimlariGuncelle(zaman);
        SimsekGuncelle(zaman);
    }

    void IsikGuncelle(CanliIsik c, float t)
    {
        GirisPlani.Isik p = c.p;
        bool acik = t >= p.bas && t < p.son;
        if (!acik)
        {
            if (c.l != null) c.l.enabled = false;
            return;
        }
        if (!c.yandi)
        {
            c.yandi = true;
            Color alevRengi = p.tur == GirisPlani.IsikTuru.Fisek ? new Color(1f, 0.3f, 0.25f) : Color.white;
            GameObject pf = p.alev >= 2 ? v?.buyukAlev : p.alev == 1 ? v?.ortaAlev : p.tur == GirisPlani.IsikTuru.Fisek ? v?.kucukAlev : null;
            if (pf != null) c.alev = Alev(pf, Zemine(p.konum), p.alevOlcek, alevRengi);
            if (p.duman) c.duman = Duman(p.konum + Vector3.up * (p.tur == GirisPlani.IsikTuru.Fisek ? 0.1f : 1.2f), p.dumanOlcek, p.dumanRengi);
            LightType lt = p.tur == GirisPlani.IsikTuru.Projektor ? LightType.Spot : LightType.Point;
            c.l = YeniIsik("Giris_" + p.tur, lt, p.konum + p.isikOfset, p.renk, p.menzil);
            if (lt == LightType.Spot)
            {
                c.l.spotAngle = p.aci;
                c.l.innerSpotAngle = p.aci * 0.55f;
            }
        }
        c.l.enabled = true;
        // tutuşma: ilk yarım saniyede büyür
        float tut = Mathf.Clamp01((t - p.bas) / 0.5f);
        float k;
        switch (p.tur)
        {
            case GirisPlani.IsikTuru.Ates:
                k = 0.72f + 0.2f * Gurultu(c.tohum, t * 6f) + 0.08f * Gurultu(c.tohum + 3f, t * 21f);
                c.l.transform.position = p.konum + p.isikOfset + new Vector3(Gurultu(c.tohum + 5f, t * 4f) - 0.5f, 0f, Gurultu(c.tohum + 9f, t * 4f) - 0.5f) * 0.3f;
                break;
            case GirisPlani.IsikTuru.Fisek:
                k = 0.62f + 0.38f * Gurultu(c.tohum, t * 17f);
                break;
            case GirisPlani.IsikTuru.Flasor:
                k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Sin(t * Mathf.PI * 2f / p.periyot) * 4f));
                break;
            case GirisPlani.IsikTuru.Titrek:
                // arızalı floresan: çoğu an yanık, ara ara söner, vızıldar
                float n = Gurultu(c.tohum, t * 9f);
                k = n < 0.3f ? 0.06f : (n < 0.37f ? 0.5f : 0.85f + 0.15f * Gurultu(c.tohum + 2f, t * 50f));
                break;
            default:
                // projektör: iki nokta arasında ileri geri tarar
                float u = 0.5f - 0.5f * Mathf.Cos((t - p.bas) * Mathf.PI * 2f / p.periyot);
                Vector3 h = Vector3.Lerp(p.hedef0, p.hedef1, u);
                c.l.transform.rotation = Quaternion.LookRotation(h - c.l.transform.position);
                k = 1f;
                break;
        }
        c.l.intensity = p.guc * k * tut;
    }

    void PatlamaGuncelle(Patlayan p, float t)
    {
        GirisPlani.Olay o = p.o;
        float dt = t - o.an;
        if (dt < 0f) return;
        bool elektrik = o.tur == GirisPlani.OlayTuru.ElektrikPatlamasi;
        if (!p.oldu)
        {
            p.oldu = true;
            if (p.efekt != null)
            {
                p.efekt.SetActive(true);
                foreach (ParticleSystem ps in p.efekt.GetComponentsInChildren<ParticleSystem>(true)) ps.Play();
            }
            p.isik = YeniIsik(elektrik ? "Giris_ElektrikIsigi" : "Giris_PatlamaIsigi", LightType.Point, o.konum + Vector3.up * 1.6f * o.guc,
                              elektrik ? new Color(0.55f, 0.78f, 1f) : new Color(1f, 0.55f, 0.24f), 26f * o.guc);
            if (o.alevBirak)
            {
                var ates = new GirisPlani.Isik { tur = GirisPlani.IsikTuru.Ates, konum = o.konum, isikOfset = Vector3.up * 1.1f, renk = new Color(1f, 0.5f, 0.2f), guc = 5f, menzil = 11f, bas = t + 0.25f, alev = 1, alevOlcek = 1f, duman = true, dumanOlcek = 1.2f, dumanRengi = new Color(0.45f, 0.42f, 0.4f) };
                isiklar.Add(new CanliIsik { p = ates, tohum = UnityEngine.Random.value * 50f });
            }
            var k = SesKutuphanesi.Al();
            if (k != null)
            {
                if (elektrik)
                {
                    Ses(k.elektrikCarpmasi, o.konum, 1f, 0.7f, 0.8f, 4f, 90f);
                    Ses(k.elektrikCarpmasi, o.konum, 1f, 1.1f, 1.25f, 4f, 90f);
                    Ses(k.bombaPatlamasi, o.konum, 0.55f, 1.15f, 1.25f, 10f, 160f);
                }
                else Ses(k.bombaPatlamasi, o.konum, 1f, 0.82f, 0.95f, 14f, 240f);
            }
            patladi?.Invoke(o.konum, o.yaricap, elektrik ? 2f : 7f);
            if (elektrik)
            {
                Karart(o.konum, 0f, 0f, t, 0.05f);
                // kutunun dört yanından kıvılcım fışkırır
                if (v != null && v.kivilcim != null)
                    for (int i = 0; i < 5; i++)
                    {
                        Vector3 yer = o.konum + new Vector3(UnityEngine.Random.Range(-2.6f, 2.6f), UnityEngine.Random.Range(-0.6f, 1.6f), UnityEngine.Random.Range(-0.3f, 0.6f));
                        GameObject g = Alev(v.kivilcim, yer, 3f, Color.white);
                        g.transform.rotation = Quaternion.LookRotation(Vector3.up + UnityEngine.Random.onUnitSphere * 0.8f);
                        Object.Destroy(g, 3f);
                    }
            }
        }
        if (p.isik != null)
        {
            float tepe = elektrik ? 70f : 55f;
            float k = dt < 0.06f ? dt / 0.06f : Mathf.Exp(-(dt - 0.06f) / (elektrik ? 0.18f : 0.35f));
            if (elektrik) k *= 0.55f + 0.45f * Gurultu(3f, t * 40f);
            p.isik.intensity = tepe * o.guc * k;
            if (k < 0.01f && dt > 0.5f)
            {
                Object.Destroy(p.isik.gameObject);
                p.isik = null;
            }
        }
        if (dt < 0.6f) Sarsinti = Mathf.Max(Sarsinti, (1f - dt / 0.6f) * o.sarsinti);
    }

    void Ses(AudioClip[] klipler, Vector3 p, float ses, float p0, float p1, float min, float max)
    {
        AudioSource a = SesCalar.Cal(klipler, p, ses, p0, p1, min, max);
        if (a != null) sesler.Add(a);
    }

    // karanlık dalga: merkeze uzaktan yakına (yaricap 0 = hepsi; icYaricap içindekiler yanık kalır)
    void Karart(Vector3 merkez, float yaricap, float icYaricap, float bas, float sure)
    {
        var secilen = new List<Lamba>();
        foreach (Lamba l in lambalar)
        {
            if (l.s == null || l.olum <= bas) continue;
            float u = (LambaNoktasi(l.s) - merkez).sqrMagnitude;
            if (yaricap > 0f)
            {
                // kendi sönme anı olan (patlayacak) lamba dalgaya katılmaz
                if (l.olum != float.MaxValue || u > yaricap * yaricap || u < icYaricap * icYaricap) continue;
            }
            secilen.Add(l);
        }
        secilen.Sort((a, b) => (LambaNoktasi(b.s) - merkez).sqrMagnitude.CompareTo((LambaNoktasi(a.s) - merkez).sqrMagnitude));
        for (int i = 0; i < secilen.Count; i++)
            secilen[i].olum = bas + (secilen.Count > 1 ? sure * i / (secilen.Count - 1) : 0f);
        if (yaricap <= 0f)
            foreach (SavunmaNoktasi sn in SavunmaNoktasi.Hepsi)
            {
                GameObject u = GameObject.Find("UyariLambasi_" + sn.name);
                if (u != null && u.activeSelf)
                {
                    u.SetActive(false);
                    uyariLambalari.Add(u);
                }
            }
    }

    bool karartmalarKuruldu;

    void LambalariGuncelle(float t)
    {
        if (!karartmalarKuruldu)
        {
            karartmalarKuruldu = true;
            foreach (GirisPlani.Olay o in plan.olaylar)
                if (o.tur == GirisPlani.OlayTuru.Karartma) Karart(o.konum, o.yaricap, o.icYaricap, o.an, o.sure);
        }
        foreach (Lamba l in lambalar)
        {
            if (l.s == null || l.olum == float.MaxValue) continue;
            float dt = t - l.olum;
            float c;
            if (dt < -0.7f) c = 1f;
            else if (dt < 0f)
            {
                // sönmeden önce cızırdayıp titrer
                float n = Mathf.PerlinNoise(l.olum * 3.1f, t * 22f);
                c = n < 0.45f ? 0.05f : (n < 0.6f ? 0.5f : 1.1f);
            }
            else
            {
                if (l.patlar && !l.patladi)
                {
                    l.patladi = true;
                    Vector3 p = LambaNoktasi(l.s);
                    Kivilcim(p, 4f, Vector3.down);
                }
                c = l.patlar && dt < 0.07f ? 3f : 0f;
            }
            l.s.disCarpan = c;
        }
    }

    // kıvılcım saçılması + cızırtı
    void Kivilcim(Vector3 p, float olcek, Vector3 yon)
    {
        if (v != null && v.kivilcim != null)
        {
            GameObject g = Alev(v.kivilcim, p, olcek, Color.white);
            g.transform.rotation = Quaternion.LookRotation(yon);
            Object.Destroy(g, 3f);
        }
        var k = SesKutuphanesi.Al();
        if (k != null) Ses(k.elektrikCarpmasi, p, 1f, 0.95f, 1.1f, 3f, 60f);
    }

    void KivilcimlariGuncelle(float t)
    {
        foreach (GirisPlani.Olay o in plan.olaylar)
        {
            if (o.tur != GirisPlani.OlayTuru.Kivilcim || o.yapildi || t < o.an) continue;
            o.yapildi = true;
            Kivilcim(o.konum, 2.5f * o.guc, Vector3.up + UnityEngine.Random.onUnitSphere * 0.6f);
            Sarsinti = Mathf.Max(Sarsinti, o.sarsinti);
            // kıvılcımla birlikte kısa mavi parlama
            if (kivilcimIsigi == null) kivilcimIsigi = YeniIsik("Giris_KivilcimIsigi", LightType.Point, o.konum, new Color(0.6f, 0.8f, 1f), 8f);
            kivilcimIsigi.transform.position = o.konum + Vector3.up * 0.3f;
            kivilcimAni = t;
        }
        if (kivilcimIsigi != null)
        {
            float d = t - kivilcimAni;
            kivilcimIsigi.intensity = d < 0.25f ? 9f * (1f - d / 0.25f) * (0.5f + 0.5f * Gurultu(5f, t * 45f)) : 0f;
        }
    }

    Light kivilcimIsigi;
    float kivilcimAni = -10f;

    // fırtına: kameraya bağlı yağmur (dünyada düşer, kamera dönünce damlalar savrulmasın)
    public void Yagmur(Camera kamera)
    {
        Material kaynak = Resources.Load<Material>("Efektler/Malzeme/MetalSparks_Ek");
        if (kaynak == null) return;
        // kıvılcım malzemesi turuncu: damlalar için soğuk renk
        var m = new Material(kaynak);
        m.SetColor("_BaseColor", new Color(0.75f, 0.85f, 1f, 1f));
        m.SetColor("_Color", new Color(0.75f, 0.85f, 1f, 1f));
        yagmurMalzemesi = m;
        var g = new GameObject("GirisYagmur");
        g.transform.SetParent(kamera.transform, false);
        g.transform.localPosition = new Vector3(0f, 7f, 6f);
        g.transform.localRotation = Quaternion.identity;
        var ps = g.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var ana = ps.main;
        ana.loop = true;
        ana.duration = 5f;
        ana.startLifetime = 1.1f;
        ana.startSpeed = 0f;
        ana.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.022f);
        ana.startColor = new Color(0.62f, 0.72f, 0.9f, 0.32f);
        ana.simulationSpace = ParticleSystemSimulationSpace.World;
        ana.maxParticles = 4000;
        ana.prewarm = true;
        var e = ps.emission;
        e.rateOverTime = 2600f;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Box;
        sh.scale = new Vector3(22f, 0.2f, 22f);
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-2.2f, -1.6f);
        vel.y = new ParticleSystem.MinMaxCurve(-15f, -12f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
        var r = g.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = m;
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.velocityScale = 0.045f;
        r.lengthScale = 2f;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();
        yagmur = g;
    }

    GameObject yagmur;
    Material yagmurMalzemesi;

    // çekim değişince kameranın yeni yerinde de yağmur hemen yağıyor olsun
    public void Kesme()
    {
        if (yagmur == null) return;
        var ps = yagmur.GetComponent<ParticleSystem>();
        ps.Simulate(1.2f, true, false, false);
        ps.Play();
    }

    // ---------------------------------------------------------------- şimşek
    void SimsekGuncelle(float t)
    {
        simsek = 0f;
        foreach (GirisPlani.Olay o in plan.olaylar)
        {
            if (o.tur != GirisPlani.OlayTuru.Simsek) continue;
            float d = t - o.an;
            if (d < 0f || d > 1.6f) continue;
            // çift çakış: kısa parlama, söner, ikinci uzun çakış
            float f;
            if (d < 0.05f) f = 1f;
            else if (d < 0.11f) f = 0.12f;
            else if (d < 0.19f) f = 0.9f;
            else f = 0.75f * Mathf.Exp(-(d - 0.19f) / 0.22f);
            simsek = Mathf.Max(simsek, f * o.guc);
            if (d < 0.3f) Sarsinti = Mathf.Max(Sarsinti, o.sarsinti * (1f - d / 0.3f));
        }
    }

    // GeceGunduzSistemi her Update'te ışığı / ortamı yeniden yazıyor; şimşek bunun üstüne her kare eklenir
    public void SonIsik()
    {
        if (simsek <= 0.001f) return;
        if (gun != null && gun.gunes != null)
        {
            Light g = gun.gunes;
            g.color = Color.Lerp(g.color, new Color(0.72f, 0.82f, 1f), Mathf.Clamp01(simsek));
            g.intensity += simsek * plan.simsekGucu;
            g.shadows = LightShadows.Soft;
            g.shadowStrength = 0.8f;
        }
        Color ek = new Color(0.32f, 0.38f, 0.5f) * simsek;
        RenderSettings.ambientSkyColor += ek;
        RenderSettings.ambientEquatorColor += ek * 0.7f;
        RenderSettings.ambientGroundColor += ek * 0.35f;
        RenderSettings.fogColor += new Color(0.1f, 0.12f, 0.16f) * simsek;
        Material gok = RenderSettings.skybox;
        if (gok != null)
        {
            if (gok.HasProperty("_Exposure")) gok.SetFloat("_Exposure", gok.GetFloat("_Exposure") * (1f + 4f * simsek));
            else if (gok.HasProperty("_Tint")) gok.SetColor("_Tint", gok.GetColor("_Tint") * (1f + 2f * simsek));
        }
    }

    // kesmede: sesler susar
    public void Sustur()
    {
        foreach (AudioSource a in sesler) if (a != null) a.Stop();
        sesler.Clear();
    }

    // devirde: lambalar, uyarı ışıkları geri; yaratılan her şey silinir
    public void Temizle()
    {
        foreach (Lamba l in lambalar) if (l.s != null) l.s.disCarpan = 1f;
        foreach (GameObject u in uyariLambalari) if (u != null) u.SetActive(true);
        uyariLambalari.Clear();
        Sustur();
        if (yagmur != null) Object.Destroy(yagmur);
        if (yagmurMalzemesi != null) Object.Destroy(yagmurMalzemesi);
        if (kok != null) Object.Destroy(kok.gameObject);
        foreach (Patlayan p in patlamalar) if (p.isik != null) Object.Destroy(p.isik.gameObject);
    }
}
