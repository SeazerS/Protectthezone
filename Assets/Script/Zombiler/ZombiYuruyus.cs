using UnityEngine;

// zombi yürüyüş çeşidi (21.11, kullanıcı: "zombilerin yürüyüşlerini farklılaştır"): her zombi doğarken kendi gaitini seçer:
// karışım ağacından klip (Yuruyus 0 = düz, 1 = yaralı, 2 = mutant; aradakiler karışım; YuruyusCesitKurulum) + ayna, üstüne kodla gövde katmanı:
// kambur, baş yatık / eğik, adımla salınan omuzlar, yavaş yalpa, bazısında sarkık kol, yaralı yürüyenlerde ara ara tökezleme.
// Animator'dan sonra ekleme olarak (LateUpdate); vuruş / ölüm / çığlık / donmada söner. Dusman.Start ekler; dev ve boss hariç, koşucuda hafif
[DefaultExecutionOrder(-70)]
public class ZombiYuruyus : MonoBehaviour
{
    public static ZombiYuruyus Kur(Dusman d)
    {
        if (d == null) return null;
        var v = d.GetComponent<ZombiYuruyus>();
        if (v == null) v = d.gameObject.AddComponent<ZombiYuruyus>();
        return v;
    }

    // test / istatistik
    public float Yuruyus { get; private set; } = -1f;
    public bool Ayna { get; private set; }
    public float Kambur => kambur;
    public float BasYatma => basYatma;
    public bool SarkikKol => kolSarkma > 0f;

    Dusman dusman;
    Animator animator;
    BombaciAsker bombaci;
    int geriAlmaKaresi = -1;
    readonly Transform[] kemikler = new Transform[7];
    readonly Quaternion[] taban = new Quaternion[7];
    bool yazildi, hazir, kosucu, kolSol;
    float kambur, basYatma, basEgim, salinimGenlik, yalpa, kolSarkma, dirsek, tohum, agirlik, tokezleme, sonrakiTokezleme;

    void Start()
    {
        dusman = GetComponent<Dusman>();
        animator = GetComponent<Animator>();
        if (dusman == null || animator == null || !animator.isHuman || GetComponent<BossZombi>() != null || dusman.bombaHasari > 0f) { enabled = false; return; }
        bombaci = GetComponent<BombaciAsker>();
        string ad = gameObject.name;
        kosucu = ad.StartsWith("Parasite");
        tohum = Random.value * 100f;
        bool yuruyusVar = false, aynaVar = false;
        foreach (var p in animator.parameters)
        {
            if (p.name == "Yuruyus" && p.type == AnimatorControllerParameterType.Float) yuruyusVar = true;
            if (p.name == "YurumeAyna" && p.type == AnimatorControllerParameterType.Bool) aynaVar = true;
        }
        // klip: türün kendi yürüyüşü yarı yarıya, kalanı 0-2 arası rastgele karışım (izci kız küçük: mutantı az)
        float kendi = ad.StartsWith("Zombiegirl") ? 1f : 0f;
        if (yuruyusVar)
        {
            Yuruyus = Random.value < 0.5f ? kendi : ad.StartsWith("Girlscout") ? Random.Range(0f, 1.3f) : Random.Range(0f, 2f);
            animator.SetFloat("Yuruyus", Yuruyus);
        }
        if (aynaVar) { Ayna = Random.value < 0.5f; animator.SetBool("YurumeAyna", Ayna); }
        // gövde katmanı ölçüleri (derece)
        kambur = kosucu ? 0f : Random.Range(0f, 14f) * (Random.value < 0.7f ? 1f : 0.3f);
        basYatma = Random.Range(-12f, 12f);
        basEgim = Random.Range(-6f, 10f);
        salinimGenlik = kosucu ? 1.5f : Random.Range(1.5f, 6f);
        yalpa = Random.Range(0f, 3f);
        bool sarkik = !kosucu && Random.value < 0.35f;
        kolSarkma = sarkik ? Random.Range(22f, 40f) : 0f;
        dirsek = sarkik ? Random.Range(8f, 18f) : 0f;
        kolSol = Random.value < 0.5f;
        kemikler[0] = animator.GetBoneTransform(HumanBodyBones.Spine);
        kemikler[1] = animator.GetBoneTransform(HumanBodyBones.Chest);
        kemikler[2] = animator.GetBoneTransform(HumanBodyBones.UpperChest);
        kemikler[3] = animator.GetBoneTransform(HumanBodyBones.Neck);
        kemikler[4] = animator.GetBoneTransform(HumanBodyBones.Head);
        kemikler[5] = animator.GetBoneTransform(kolSol ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
        kemikler[6] = animator.GetBoneTransform(kolSol ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
        sonrakiTokezleme = Time.time + Random.Range(6f, 16f);
        hazir = true;
    }

    // animatör ekran dışında kemikleri yazmazsa eklediğimiz birikmesin: her karenin başında geri al
    void Update()
    {
        if (!yazildi) return;
        TabaniYaz();
        yazildi = false;
        geriAlmaKaresi = Time.frameCount;
    }

    void TabaniYaz()
    {
        for (int i = 0; i < kemikler.Length; i++) if (kemikler[i] != null) kemikler[i].localRotation = taban[i];
    }

    // VurusTepkisi tabanını bizim katmanın üstünden alıp bizden sonra geri yazıyor: o bitince bizimki bir daha yazılır (ekran dışında katman birikiyordu)
    public void YenidenGeriAl()
    {
        if (geriAlmaKaresi == Time.frameCount) TabaniYaz();
    }

    bool Yuruyor()
    {
        if (dusman.OlduMu || dusman.SaldiriyorMu || dusman.VuruyorMu || dusman.zararGormezMi || Dusman.DunyaDonuk) return false;
        // bombacı pimi çekerken / bombayı taşırken kol ve gövde onun (el ağza gitmiyor, bomba sarkık kolla eğiliyordu)
        if (bombaci != null && bombaci.Mesgul) return false;
        var s = animator.GetCurrentAnimatorStateInfo(0);
        return s.IsName("Walk") || s.IsName("Run") || s.IsName("Kos");
    }

    void LateUpdate()
    {
        if (!hazir) return;
        float dt = Time.deltaTime;
        // zaman durunca (duraklatma, son mermi kamerası) ağırlık ilerlemez ama katman yerinde kalır: poz sıçramasın
        if (dt > 0f)
        {
            bool yuru = Yuruyor();
            agirlik = Mathf.MoveTowards(agirlik, yuru ? 1f : 0f, dt * (yuru ? 2f : 5f));
            // tökezleme: yaralı yürüyüşe yakın olanlar ara ara sendeler (yürüyüş kısa süre yavaşlar, gövde öne çöker)
            if (yuru && Yuruyus > 0.5f && Yuruyus < 1.5f && Time.time >= sonrakiTokezleme)
            {
                sonrakiTokezleme = Time.time + Random.Range(7f, 18f);
                dusman.Sendele(0.35f, 0.45f);
                tokezleme = 1f;
            }
            tokezleme = Mathf.MoveTowards(tokezleme, 0f, dt * 2.2f);
        }
        if (agirlik <= 0.001f) return;
        for (int i = 0; i < kemikler.Length; i++) if (kemikler[i] != null) taban[i] = kemikler[i].localRotation;
        yazildi = true;
        float w = agirlik;
        float faz = animator.GetCurrentAnimatorStateInfo(0).normalizedTime * Mathf.PI * 2f;   // bir döngü = iki adım
        Vector3 sag = transform.right, on = transform.forward, yukari = Vector3.up;
        float tok = tokezleme * tokezleme * (3f - 2f * tokezleme);
        float egim = (kambur + 10f * tok) * w;
        float yatma = Mathf.Sin(faz) * salinimGenlik * w;
        float donme = Mathf.Sin(Time.time * 1.9f + tohum) * yalpa * w;
        // gövde: kambur öne, adımla omuz yatması, yavaş yalpa
        Dondur(kemikler[0], Quaternion.AngleAxis(egim * 0.45f, sag) * Quaternion.AngleAxis(yatma * 0.4f, on) * Quaternion.AngleAxis(donme * 0.5f, yukari));
        Dondur(kemikler[1], Quaternion.AngleAxis(egim * 0.35f, sag) * Quaternion.AngleAxis(yatma * 0.35f, on) * Quaternion.AngleAxis(donme * 0.5f, yukari));
        Dondur(kemikler[2], Quaternion.AngleAxis(egim * 0.2f, sag) * Quaternion.AngleAxis(yatma * 0.25f, on));
        // baş: sabit yatık / eğik; kamburda bakış yine öne (boyun geri açılır)
        Dondur(kemikler[3], Quaternion.AngleAxis((-egim * 0.5f + basEgim * 0.4f * w), sag) * Quaternion.AngleAxis(basYatma * 0.4f * w, on));
        Dondur(kemikler[4], Quaternion.AngleAxis((-egim * 0.3f + basEgim * 0.6f * w), sag) * Quaternion.AngleAxis(basYatma * 0.6f * w, on));
        // sarkık kol: omuz düşer, dirsek açılır
        if (kolSarkma > 0f)
        {
            Dondur(kemikler[5], Quaternion.AngleAxis(kolSarkma * w, sag));
            Dondur(kemikler[6], Quaternion.AngleAxis(dirsek * w, sag));
        }
    }

    static void Dondur(Transform t, Quaternion q)
    {
        if (t != null) t.rotation = q * t.rotation;
    }
}

// 08.12 devin adım döngüsü yalnız yürürken çalsın: vururken, sersemken, dururken susar, yürüyünce kaldığı yerden sürer
public class AdimDongusu : MonoBehaviour
{
    Dusman dusman;
    AudioSource kaynak;
    Animator animator;
    UnityEngine.AI.NavMeshAgent ajan;
    float taban, agirlik;
    bool duraklatildi;

    // test bakıyor
    public bool Yuruyor { get; private set; }
    public float Agirlik => agirlik;
    public float Taban => taban;
    public bool Duraklatildi => duraklatildi;

    public static AdimDongusu Kur(Dusman d, AudioSource k)
    {
        if (d == null || k == null) return null;
        var a = d.GetComponent<AdimDongusu>();
        if (a == null) a = d.gameObject.AddComponent<AdimDongusu>();
        a.dusman = d;
        a.kaynak = k;
        a.taban = k.volume;
        a.animator = d.GetComponent<Animator>();
        a.ajan = d.GetComponent<UnityEngine.AI.NavMeshAgent>();
        k.volume = 0f;
        return a;
    }

    bool YuruyorMu()
    {
        if (dusman.OlduMu || dusman.VuruyorMu || dusman.SaldiriyorMu || dusman.Sersem) return false;
        if (ajan == null || !ajan.enabled || !ajan.isOnNavMesh || ajan.isStopped || ajan.velocity.sqrMagnitude < 0.04f) return false;
        if (animator == null) return true;
        var s = animator.GetCurrentAnimatorStateInfo(0);
        return s.IsName("Walk") || s.IsName("Run") || s.IsName("Kos");
    }

    // düzey her kare buradan yazılıyor: boss girişinde SesKapisi üstüne kısıyor
    void Update()
    {
        if (dusman == null || kaynak == null || dusman.OlduMu) { enabled = false; return; }
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        Yuruyor = YuruyorMu();
        agirlik = Mathf.MoveTowards(agirlik, Yuruyor ? 1f : 0f, dt * (Yuruyor ? 6f : 4f));
        kaynak.volume = taban * agirlik;
        if (agirlik <= 0f && !duraklatildi) { kaynak.Pause(); duraklatildi = true; }
        else if (agirlik > 0f && duraklatildi) { kaynak.UnPause(); duraklatildi = false; }
    }
}
