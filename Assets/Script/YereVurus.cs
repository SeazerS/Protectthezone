using UnityEngine;
using UnityEngine.Rendering;

// hulk iki yumruğunu yere indirir: toz halkası, yer sarsıntısı, tok ses
public class YereVurus : MonoBehaviour
{
    [Tooltip("Oyuncu bu kadar (m) yakinsa kamera sarsilir.")]
    public float sarsintiMenzili = 14f;
    [Range(0f, 1f)] public float sesSeviyesi = 0.55f;

    Animator anim;
    Transform solEl, sagEl;
    ParticleSystem toz, halka;
    float sonVurus = -9f;
    int maske;

    static AudioClip gumleme;
    static Material tozMat, halkaMat;

    void Start()
    {
        anim = GetComponent<Animator>();
        if (anim != null && anim.isHuman)
        {
            solEl = anim.GetBoneTransform(HumanBodyBones.LeftHand);
            sagEl = anim.GetBoneTransform(HumanBodyBones.RightHand);
        }
        maske = Physics.DefaultRaycastLayers & ~((1 << 2) | (1 << 8) | (1 << 9));
    }

    // klipteki olay: Dusman'daki aynı adlı metotla birlikte gelir, girişteki aktörde de
    public void SaldiriVurusu()
    {
        if (!isActiveAndEnabled || Time.time - sonVurus < 0.4f) return;
        sonVurus = Time.time;
        float olcek = Mathf.Abs(transform.lossyScale.y);
        Vector3 p = solEl != null && sagEl != null ? (solEl.position + sagEl.position) * 0.5f : transform.position + transform.forward * 0.6f * olcek;
        p = Zemin(p);
        Efekt(p, olcek);

        if (gumleme == null) gumleme = Resources.Load<AudioClip>("BossGirisi/boss_darbe");
        SesCalar.Cal(gumleme, p, sesSeviyesi, 1.12f, 1.28f, 3f, 45f);

        Transform kam = Camera.main != null ? Camera.main.transform : null;
        if (kam != null && KameraTepmesi.Instance != null && !GirisSahnesi.Oynuyor)
        {
            float k = 1f - Vector3.Distance(kam.position, p) / sarsintiMenzili;
            if (k > 0f) KameraTepmesi.Instance.Titret(-0.7f * k, (Random.value < 0.5f ? -0.45f : 0.45f) * k);
        }
    }

    Vector3 Zemin(Vector3 p)
    {
        float en = float.PositiveInfinity, y = transform.position.y;
        foreach (RaycastHit h in Physics.RaycastAll(p + Vector3.up * 1.2f, Vector3.down, 4f, maske, QueryTriggerInteraction.Ignore))
        {
            if (h.collider.transform.IsChildOf(transform) || h.distance >= en) continue;
            en = h.distance;
            y = Mathf.Max(h.point.y, transform.position.y - 0.3f);
        }
        p.y = y;
        return p;
    }

    void Efekt(Vector3 p, float olcek)
    {
        if (toz == null) Kur();
        if (toz != null)
        {
            toz.transform.position = p + Vector3.up * 0.05f;
            toz.transform.localScale = Vector3.one * Mathf.Clamp(olcek / 1.9f, 0.6f, 1.4f);
            toz.Emit(18);
        }
        if (halka != null)
        {
            halka.transform.position = p + Vector3.up * 0.04f;
            halka.Emit(1);
        }
    }

    void Kur()
    {
        if (tozMat == null) tozMat = Resources.Load<Material>("Efektler/Malzeme/DustPuffParticle_D");
        if (halkaMat == null) halkaMat = Resources.Load<Material>("Efektler/Malzeme/namlu_halka_Ek");
        if (tozMat != null)
        {
            toz = Ps("YereVurusTozu", tozMat, ParticleSystemRenderMode.Billboard, 40);
            var ana = toz.main;
            ana.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.6f);
            ana.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 4.5f);
            ana.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
            ana.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            ana.startColor = new ParticleSystem.MinMaxGradient(new Color(0.4f, 0.37f, 0.33f, 0.55f), new Color(0.3f, 0.28f, 0.25f, 0.45f));
            ana.gravityModifier = -0.04f;
            var sh = toz.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = 0.35f;
            sh.radiusThickness = 0f;
            sh.rotation = new Vector3(-90f, 0f, 0f);
            var ts = toz.textureSheetAnimation;
            ts.enabled = true;
            ts.numTilesX = ts.numTilesY = 2;
            ts.startFrame = new ParticleSystem.MinMaxCurve(0f, 3.99f);
            ts.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
            var hiz = toz.limitVelocityOverLifetime;
            hiz.enabled = true;
            hiz.drag = 2.4f;
            var bo = toz.sizeOverLifetime;
            bo.enabled = true;
            bo.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.5f, 1f, 2.2f));
            var rk = toz.colorOverLifetime;
            rk.enabled = true;
            rk.color = Solma(0.06f, 0.45f);
        }
        if (halkaMat != null)
        {
            halka = Ps("YereVurusHalkasi", halkaMat, ParticleSystemRenderMode.HorizontalBillboard, 3);
            var ana = halka.main;
            ana.startLifetime = 0.45f;
            ana.startSize = 4.2f;
            ana.startColor = new Color(0.8f, 0.72f, 0.62f, 0.5f);
            var bo = halka.sizeOverLifetime;
            bo.enabled = true;
            bo.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.1f, 0f, 3f), new Keyframe(1f, 1f, 0.2f, 0f)));
            var rk = halka.colorOverLifetime;
            rk.enabled = true;
            rk.color = Solma(0.04f, 0.3f);
        }
    }

    ParticleSystem Ps(string ad, Material m, ParticleSystemRenderMode mod, int azami)
    {
        var g = new GameObject(ad);
        // zombi ölüp yok olsa da toz bitene kadar kalsın diye köke değil sahneye
        g.transform.SetParent(null, false);
        var ps = g.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var ana = ps.main;
        ana.loop = true;
        ana.playOnAwake = false;
        ana.startSpeed = 0f;
        ana.simulationSpace = ParticleSystemSimulationSpace.World;
        ana.maxParticles = azami;
        var em = ps.emission;
        em.enabled = false;
        var sh = ps.shape;
        sh.enabled = false;
        var r = g.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = m;
        r.renderMode = mod;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        ps.Play();
        return ps;
    }

    static ParticleSystem.MinMaxGradient Solma(float gir, float cik)
    {
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, gir), new GradientAlphaKey(1f, cik), new GradientAlphaKey(0f, 1f) });
        return new ParticleSystem.MinMaxGradient(g);
    }

    void OnDestroy()
    {
        // toz havadayken kaybolmasın: bitince silinsin
        if (toz != null) Destroy(toz.gameObject, 2f);
        if (halka != null) Destroy(halka.gameObject, 1f);
    }
}
