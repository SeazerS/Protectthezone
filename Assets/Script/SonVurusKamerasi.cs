using System;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// son zombiyi öldüren mermi (18.11): zaman donar, kendi kameramız namlunun yanından dönen mermiyi zombiye kadar izler (havayı yaran halkalar, iz),
// son metrelerde yana açılıp girişi gösterir; mermi gövdeye girdiği AN ertelenen isabet işlenir (kan, yara, uzuv, ölüm) ve ölüm zombinin etrafında
// dönen ağır çekimde izlenir; ZAFER çarpar, siyaha geçilir, panel açılır.
// SilahTemel.IsabetIsle son zombiye öldürücü isabeti erteler (Ertele), GameManager.WinGame paneli buraya bırakır (ZaferiBekle).
// Bomba / balta / ateşle biterse eski ZaferSahnesi. Batch'te (oyun otomasyonu) -sonMermiGoster yoksa hiç başlamaz.
public class SonVurusKamerasi : MonoBehaviour
{
    public struct Isabet
    {
        public SilahTemel silah;
        public RaycastHit hit;
        public Vector3 kaynak, yon, nokta;
        public float pay, vurusPayi, tepkiCarpani;
        public bool kafa;
        // vurulan kemik ve noktanın kemiğe göre yeri: uçuşta zombi ağır çekimde kıpırdar, mermi o noktayı izler
        public Transform kemik;
        public Vector3 yerel;
        public Vector3 Simdi => kemik != null ? kemik.TransformPoint(yerel) : nokta;
    }

    // ---------------- dışarıdan ----------------
    static SonVurusKamerasi etkin;
    public static bool Suruyor => etkin != null;
    // test: sabit adım (sn); 0 = gerçek zaman
    public static float TestAdimi;
    public static string Evre => etkin != null ? etkin.evre : "";
    public static float Saat => etkin != null ? etkin.t : -1f;
    public static Camera Kamera => etkin != null ? etkin.kam : null;
    public static Canvas Tuval => etkin != null ? etkin.tuval : null;

    static Dusman zorlanan;
    static int zorlananKare = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Sifirla() { etkin = null; zorlanan = null; zorlananKare = -1; TestAdimi = 0f; TestAdayYok = false; }

    // pompalı: saçmaların toplamı öldürüyor, bu karede bu zombiye gelen bütün saçmalar ertelensin
    public static void SacmaZorla(Dusman d) { zorlanan = d; zorlananKare = Time.frameCount; }

    // true: isabet ertelendi (mermi zombiye vardığında işlenecek)
    public static bool Ertele(SilahTemel silah, Dusman d, RaycastHit hit, Vector3 kaynak, Vector3 yon, float pay, float vurusPayi, float tepkiCarpani,
                              Vector3 nokta, bool kafa, bool oldurur, Transform kemik = null)
    {
        if (silah == null || d == null) return false;
        Transform tasiyan = kemik != null ? kemik : hit.collider != null ? hit.collider.transform : null;
        var kayit = new Isabet { silah = silah, hit = hit, kaynak = kaynak, yon = yon, nokta = nokta, pay = pay, vurusPayi = vurusPayi, tepkiCarpani = tepkiCarpani, kafa = kafa,
                                 kemik = tasiyan, yerel = tasiyan != null ? tasiyan.InverseTransformPoint(nokta) : nokta };
        if (etkin != null)
        {
            // aynı atışın diğer saçmaları (aynı kare, aynı zombi) da mermiyle birlikte gitsin
            if (etkin.dusman == d && etkin.yakalamaKaresi == Time.frameCount && !etkin.isabetIslendi) { etkin.isabetler.Add(kayit); return true; }
            return false;
        }
        if (Application.isBatchMode && Array.IndexOf(Environment.GetCommandLineArgs(), "-sonMermiGoster") < 0) return false;
        var gm = GameManager.Instance;
        if (gm == null || !gm.SonDusmanMi(d)) return false;
        if (!oldurur && !(zorlanan == d && zorlananKare == Time.frameCount)) return false;
        var go = new GameObject("SonVurusKamerasi");
        var k = go.AddComponent<SonVurusKamerasi>();
        try
        {
            k.Kur(gm, d, silah, kayit);
        }
        catch (AdayYok)
        {
            // 14.12 (Fable): hiçbir yerden düzgün görünmüyor (dar köşe): kötü açı gösterilmez, isabet hemen işlenir, doğrudan ZAFER
            Debug.Log("Son mermi kamerasi: duzgun tanik yeri yok, sinematik atlandi");
            k.GeriVer();
            k.bitti = true;
            Destroy(go);
            return false;
        }
        catch (Exception e)
        {
            Debug.LogWarning("Son mermi kamerasi kurulamadi, isabet hemen islenir: " + e);
            k.GeriVer();
            Destroy(go);
            return false;
        }
        etkin = k;
        return true;
    }

    // WinGame: mermi kamerası sürüyorsa panel ölüm izlendikten sonra açılır
    public static bool ZaferiBekle(Action bitince)
    {
        if (etkin == null || !etkin.isabetIslendi) return false;
        etkin.zaferBitince = bitince;
        etkin.zafer = true;
        return true;
    }

    // ---------------- sabitler ----------------
    const float TGiris = 0.6f, TOlum = 3.4f, TKarartma = 0.45f, TAcilis = 0.8f, BantBoyu = 110f;

    // ---------------- durum ----------------
    GameManager gm;
    Dusman dusman;
    SilahTemel silah;
    int yakalamaKaresi;
    readonly List<Isabet> isabetler = new List<Isabet>();
    bool isabetIslendi, zafer, bitti, geriVerildi;
    Action zaferBitince;
    string evre = "donma";
    float t, tUcus, tCarpma, olumSure = TOlum;

    // yol: hızlı bölüm takip kamerasıyla, son metreler (sonBolum) yandan tanık kamerasıyla ağır
    Vector3 namlu0, namlu, hedef, yon, sag, ust;
    float mesafe, sonBolum, tHizli, tSon;
    int yolSayisi;
    readonly List<Vector3> sacmaHedef = new List<Vector3>();
    string tur;

    // sahnenin kendi renk ayarı (bizimki onun üstüne eklenir)
    float temelPoz, temelKontrast, temelDoygunluk, temelVinyet;

    // kamera
    Camera anaKam, kam;
    UniversalAdditionalCameraData anaVeri;
    int anaMaske;
    bool anaPost;
    Vector3 kam0Pos, tanikPos, carpmaKamPos;
    Quaternion kam0Rot, carpmaKamRot;
    float kam0Fov, carpmaFov, yorungeYaw0, yorungeMesafe0, yorungeYuk0, yorungeYon = 1f;
    Vector3 gogus;
    Transform gogusKemik;
    Renderer[] zombiRenderer;
    int engelMaskesi;

    // post
    Volume hacim;
    VolumeProfile profil;
    ColorAdjustments renk;
    Vignette vinyet;
    ChromaticAberration renkSapmasi;
    LensDistortion mercek;
    DepthOfField alan;
    FilmGrain gren;

    // arayüz
    Canvas tuval;
    RectTransform ustBant, altBant;
    Image flas, perde;
    TextMeshProUGUI etiket, silahYazi, mesafeYazi, sonEtiket, bilgi;
    HarfSlam baslik;
    bool baslikOynadi, stingCaldi;

    class GizliTuval { public CanvasGroup grup; public float alfa; public bool eklendi; }
    readonly List<GizliTuval> tuvaller = new List<GizliTuval>();
    readonly List<Renderer> gizliRenderer = new List<Renderer>();
    bool silahlarGizli;

    // ses
    AudioListener dinleyici;
    AudioLowPassFilter suzgec;
    bool suzgecEklendi;
    float suzgecKesim0 = 22000f;
    AudioSource sesDonma, sesUcus, sesIsabet, sesSting;

    // görseller
    Transform mermiKok, sicaklik, namluYildiz, carpmaFlas, carpmaHalka;
    readonly List<Transform> mermiler = new List<Transform>();
    readonly List<LineRenderer> izler = new List<LineRenderer>();
    Light anaIsik, dolguIsik, namluIsik, carpmaIsik;
    class Halka { public Transform t; public Material m; public float dogus, boy; }
    readonly List<Halka> halkalar = new List<Halka>();
    float sonHalka = -1f;
    readonly List<Material> malzemeler = new List<Material>();
    readonly List<Mesh> agler = new List<Mesh>();
    Material ekKaynak;
    static Texture2D halkaDoku, noktaDoku, cizgiDoku;
    static Mesh dortgen;

    // ---------------- kurulum ----------------
    void Kur(GameManager g, Dusman d, SilahTemel s, Isabet ilk)
    {
        gm = g; dusman = d; silah = s;
        yakalamaKaresi = Time.frameCount;
        isabetler.Add(ilk);
        korunmaOnce = d.zararGormezMi;

        tur = s is Pompalı ? "sacma" : s is Sniper ? "sniper" : s is Magnum ? "magnum" : "tufek";
        namlu0 = s.NamluNoktasi;

        engelMaskesi = Physics.DefaultRaycastLayers & ~(1 << d.gameObject.layer) & ~(1 << 8) & ~(1 << 9) & ~(1 << 2);
        // 14.12 kamera duvara / zombiye girmesin: oyuncu (8) ve yok sayılan (2) dışında her şey; vurulan zombi kemiklerinden ölçülür
        kameraMaskesi = Physics.DefaultRaycastLayers & ~(1 << 8) & ~(1 << 2);
        zombiRenderer = d.GetComponentsInChildren<Renderer>();
        var an = d.GetComponentInChildren<Animator>();
        if (an != null && an.isHuman)
        {
            gogusKemik = an.GetBoneTransform(HumanBodyBones.UpperChest);
            if (gogusKemik == null) gogusKemik = an.GetBoneTransform(HumanBodyBones.Chest);
            if (gogusKemik == null) gogusKemik = an.GetBoneTransform(HumanBodyBones.Spine);
        }
        gogus = GogusNoktasi();
        animator = an;
        GovdeKur(an);
        DigerZombileriTopla();
        BoyOlcuHesapla();
        EngelleriTopla();
        // düzgün tanık yeri yoksa burada AdayYok atılır: zaman henüz donmadı, hiçbir şey değişmedi
        YolKur();
        Time.timeScale = 0f;
        // uçuşta zaman ağır akar: hedef zombiye başka hasar (yankı, ateş, bomba) gelmesin, yeni saldırı başlatmasın
        d.zararGormezMi = true;
        OlumKlibiSec();

        KameraKur();
        HacimKur();
        TuvalleriGizle();
        ArayuzKur();
        SesKur();
        GorselleriKur();
        Uygula(0f);
    }

    Animator animator;
    bool korunmaOnce, korunmaGeriVerildi;

    void KorunmayiGeriVer()
    {
        if (korunmaGeriVerildi) return;
        korunmaGeriVerildi = true;
        if (dusman != null) dusman.zararGormezMi = korunmaOnce;
    }

    // ---- vurulan yer: kafa / gövde / kol / bacak
    enum Bolge { Kafa, Govde, Kol, Bacak }
    Bolge bolge = Bolge.Govde;
    bool arkadan, oneDusuyor;

    Bolge BolgeBul(Transform k)
    {
        if (animator == null || !animator.isHuman || k == null) return Bolge.Govde;
        bool Alti(HumanBodyBones b) { var t = animator.GetBoneTransform(b); return t != null && (k == t || k.IsChildOf(t)); }
        if (Alti(HumanBodyBones.Head) || Alti(HumanBodyBones.Neck)) return Bolge.Kafa;
        if (Alti(HumanBodyBones.LeftUpperLeg) || Alti(HumanBodyBones.RightUpperLeg)) return Bolge.Bacak;
        if (Alti(HumanBodyBones.LeftUpperArm) || Alti(HumanBodyBones.RightUpperArm) || Alti(HumanBodyBones.LeftShoulder) || Alti(HumanBodyBones.RightShoulder)) return Bolge.Kol;
        return Bolge.Govde;
    }

    // ölüm klibi vuruşa göre: bacaktan ya da arkadan vurulan dizlerinin üstüne çöküp öne düşer, önden kafa / gövde / kol geriye savrulur.
    // seçilen yön kapalıysa (siper, duvar) öbürü; ceset yine de bir şeye girerse Olum'da dışarı itilir
    void OlumKlibiSec()
    {
        var sayac = new Dictionary<Bolge, int>();
        foreach (var i in isabetler) { var b = BolgeBul(i.kemik); sayac.TryGetValue(b, out int n); sayac[b] = n + 1; }
        int enCok = -1;
        foreach (var kv in sayac) if (kv.Value > enCok || (kv.Value == enCok && kv.Key == Bolge.Kafa)) { enCok = kv.Value; bolge = kv.Key; }
        if (dusman == null || animator == null) return;
        Vector3 ileri = Vector3.ProjectOnPlane(dusman.transform.forward, Vector3.up).normalized;
        Vector3 mermi = Vector3.ProjectOnPlane(yon, Vector3.up).normalized;
        arkadan = Vector3.Dot(ileri, mermi) > 0.35f;
        bool one = bolge == Bolge.Bacak || arkadan;
        // düşeceği yer açık mı (göğüs yüksekliğinde, gövde boyu kadar; çarpıştırıcısız dekor parçaları da sayılır)
        EngelleriTopla();
        float boy = 1.15f * Mathf.Max(0.5f, dusman.transform.lossyScale.y);
        bool Acik(Vector3 y)
        {
            Vector3 bas = dusman.transform.position;
            if (Physics.SphereCast(bas + Vector3.up * 0.55f, 0.18f, y, out _, boy, engelMaskesi, QueryTriggerInteraction.Ignore)) return false;
            for (float d = 0.3f; d <= boy + 0.01f; d += 0.2f)
                foreach (float yuk in new[] { 0.25f, 0.55f })
                    if (KutuyaYakin(bas + y * d + Vector3.up * yuk, 0.16f)) return false;
            return true;
        }
        if (one && !Acik(ileri) && Acik(-ileri)) one = false;
        else if (!one && !Acik(-ileri) && Acik(ileri)) one = true;
        var klipler = Resources.Load<SonMermiKlipleri>("Zafer/SonMermiKlipleri");
        if (one && klipler != null && klipler.olumOne != null && klipler.olumGeri != null)
            oneDusuyor = OlumKlibiniDegistir(klipler.olumGeri, klipler.olumOne);
    }

    // zombinin 3 m çevresindeki küçük dekor parçaları (moloz, kırık siper, kutu): çoğunda çarpıştırıcı yok, fizik görmüyor.
    // zemin / bina / yol (büyük) ve yere yapışık düz parçalar (rögar, leke) sayılmaz
    readonly List<Bounds> engelKutulari = new List<Bounds>();

    void EngelleriTopla()
    {
        engelKutulari.Clear();
        if (dusman == null) return;
        Vector3 m = dusman.transform.position;
        // 14.12: kamera adayları (tanık, ölüm yörüngesi) 3.5 m'ye dek uzanıyor
        float r = 4.5f * Mathf.Max(1f, boyOlcu);
        // oyuncunun silahı / kolları dekor sayılmasın (yakın atışta namlu çekimi onları engel sanıyordu)
        var oyuncuParca = new HashSet<Renderer>();
        var oy = FindObjectOfType<StarterAssets.FirstPersonController>();
        if (oy != null) oyuncuParca.UnionWith(oy.GetComponentsInChildren<Renderer>(true));
        if (gm != null && gm.Weapons != null) foreach (GameObject w in gm.Weapons) if (w != null) oyuncuParca.UnionWith(w.GetComponentsInChildren<Renderer>(true));
        foreach (var mr in FindObjectsOfType<MeshRenderer>())
        {
            if (mr == null || !mr.enabled || mr.transform.IsChildOf(dusman.transform) || oyuncuParca.Contains(mr)) continue;
            Bounds b = mr.bounds;
            if (b.size.x > 4f || b.size.z > 4f || b.size.y > 4f || b.size.y < 0.15f) continue;
            if (b.max.y < m.y + 0.15f || b.min.y > m.y + 2.5f) continue;
            if (b.SqrDistance(m) > r * r) continue;
            engelKutulari.Add(b);
        }
    }

    bool KutuyaYakin(Vector3 p, float r)
    {
        foreach (var b in engelKutulari) if (b.SqrDistance(p) < r * r) return true;
        return false;
    }

    // küreyi (p, r) kutudan yatayda çıkaracak en kısa itme
    static Vector3 KutudanCikar(Bounds b, Vector3 p, float r)
    {
        Vector3 q = b.ClosestPoint(p);
        Vector3 fark = new Vector3(p.x - q.x, 0f, p.z - q.z);
        if ((p - q).sqrMagnitude > 1e-8f)
        {
            float d = (p - q).magnitude;
            if (d >= r || fark.sqrMagnitude < 1e-8f) return Vector3.zero;
            return fark.normalized * (r - d);
        }
        // merkez kutunun içinde: en yakın yan yüze
        float[] cik = { b.max.x - p.x + r, p.x - b.min.x + r, b.max.z - p.z + r, p.z - b.min.z + r };
        int en = 0;
        for (int i = 1; i < 4; i++) if (cik[i] < cik[en]) en = i;
        return en == 0 ? Vector3.right * cik[0] : en == 1 ? Vector3.left * cik[1] : en == 2 ? Vector3.forward * cik[2] : Vector3.back * cik[3];
    }

    // animatörün ölüm klibini çalışırken değiştirir (AnimatorOverrideController); durum, zaman ve parametreler korunur, poz zıplamaz
    bool OlumKlibiniDegistir(AnimationClip eski, AnimationClip yeni)
    {
        RuntimeAnimatorController temel = animator.runtimeAnimatorController;
        if (temel == null) return false;
        var liste = new List<KeyValuePair<AnimationClip, AnimationClip>>();
        AnimatorOverrideController ov;
        if (temel is AnimatorOverrideController eskiOv)
        {
            ov = new AnimatorOverrideController(eskiOv.runtimeAnimatorController);
            eskiOv.GetOverrides(liste);
        }
        else
        {
            ov = new AnimatorOverrideController(temel);
            ov.GetOverrides(liste);
        }
        bool bulundu = false;
        for (int i = 0; i < liste.Count; i++)
            if (liste[i].Key == eski) { liste[i] = new KeyValuePair<AnimationClip, AnimationClip>(eski, yeni); bulundu = true; }
        // bu zombinin ölümü başka klip (dev, boss): dokunma
        if (!bulundu) { Destroy(ov); return false; }
        ov.name = "SonMermiOlum";
        ov.ApplyOverrides(liste);
        var st = animator.GetCurrentAnimatorStateInfo(0);
        var parametreler = animator.parameters;
        var degerler = new object[parametreler.Length];
        for (int i = 0; i < parametreler.Length; i++)
        {
            var p = parametreler[i];
            if (p.type == AnimatorControllerParameterType.Float) degerler[i] = animator.GetFloat(p.nameHash);
            else if (p.type == AnimatorControllerParameterType.Int) degerler[i] = animator.GetInteger(p.nameHash);
            else if (p.type == AnimatorControllerParameterType.Bool) degerler[i] = animator.GetBool(p.nameHash);
        }
        float hiz = animator.speed;
        animator.runtimeAnimatorController = ov;
        for (int i = 0; i < parametreler.Length; i++)
        {
            var p = parametreler[i];
            if (degerler[i] is float f) animator.SetFloat(p.nameHash, f);
            else if (degerler[i] is int n) animator.SetInteger(p.nameHash, n);
            else if (degerler[i] is bool b) animator.SetBool(p.nameHash, b);
        }
        animator.speed = hiz;
        animator.Play(st.fullPathHash, 0, st.normalizedTime);
        animator.Update(0f);
        olusturulanOv = ov;
        return true;
    }

    AnimatorOverrideController olusturulanOv;

    // isabetlerden yol: pompalıda saçmalar aynı karede sonradan eklenir, ilk Update'te yeniden kurulur
    void YolKur()
    {
        yolSayisi = isabetler.Count;
        Vector3 h = Vector3.zero;
        foreach (var i in isabetler) h += i.Simdi;
        hedef = h / isabetler.Count;
        namlu = namlu0;
        Vector3 fark = hedef - namlu;
        if (fark.magnitude < 0.3f) { namlu = isabetler[0].kaynak; fark = hedef - namlu; }
        mesafe = Mathf.Max(0.3f, fark.magnitude);
        yon = fark / mesafe;
        sag = Vector3.Cross(Vector3.up, yon);
        if (sag.sqrMagnitude < 1e-4f) sag = Vector3.right;
        sag.Normalize();
        ust = Vector3.Cross(yon, sag).normalized;
        sonBolum = Mathf.Min(tur == "sacma" ? 1.5f : 1.25f, mesafe * 0.4f);
        float hizliYol = Mathf.Max(0.05f, mesafe - sonBolum - SCikis);
        tHizli = Mathf.Clamp(0.55f + hizliYol * 0.035f, 0.6f, 1.4f);
        tSon = tur == "sacma" ? 0.7f : 0.85f;
        tUcus = tHizli + tSon;
        tCarpma = TGiris + tUcus;
        Vector3 tanik0 = tanikPos;
        // kurulumda düzgün tanık yeri yoksa sinematik hiç başlamaz; sonradan (saçmalar eklenince) bulunamazsa eskisi kalır
        if (!TanikSec())
        {
            if (!yolKuruldu) throw new AdayYok();
            tanikPos = tanik0;
        }
        yolKuruldu = true;
        tanikOfset = tanikPos - hedef;
    }

    bool yolKuruldu;

    Vector3 tanikOfset;

    // zombi ağır çekimde kıpırdıyor: hedef vurulan kemikle gider, yol / tanık kamerası onunla güncellenir (mesafe ve zamanlama ilk hâlinde kalır)
    void HedefiIzle()
    {
        if (isabetler.Count == 0) return;
        Vector3 h = Vector3.zero;
        for (int i = 0; i < isabetler.Count; i++)
        {
            Vector3 p = isabetler[i].Simdi;
            h += p;
            if (i < sacmaHedef.Count) sacmaHedef[i] = p;
        }
        hedef = h / isabetler.Count;
        Vector3 fark = hedef - namlu;
        if (fark.sqrMagnitude < 1e-4f) return;
        yon = fark.normalized;
        Vector3 s = Vector3.Cross(Vector3.up, yon);
        if (s.sqrMagnitude > 1e-4f) sag = s.normalized;
        ust = Vector3.Cross(yon, sag).normalized;
        tanikPos = hedef + tanikOfset;
    }

    void KameraKur()
    {
        anaKam = gm.benimCam != null ? gm.benimCam : Camera.main;
        if (anaKam == null) throw new Exception("oyuncu kamerasi yok");
        var go = new GameObject("SonMermiKamera");
        kam = go.AddComponent<Camera>();
        kam.CopyFrom(anaKam);
        kam.targetTexture = null;
        kam.depth = anaKam.depth + 5f;
        kam.nearClipPlane = 0.01f;
        kam.farClipPlane = Mathf.Max(anaKam.farClipPlane, 250f);
        kam0Pos = anaKam.transform.position;
        kam0Rot = anaKam.transform.rotation;
        kam0Fov = anaKam.fieldOfView;
        anaVeri = anaKam.GetUniversalAdditionalCameraData();
        var veri = kam.GetUniversalAdditionalCameraData();
        veri.renderPostProcessing = true;
        veri.renderShadows = true;
        veri.requiresDepthOption = CameraOverrideOption.On;
        if (anaVeri != null)
        {
            veri.antialiasing = anaVeri.antialiasing;
            veri.antialiasingQuality = anaVeri.antialiasingQuality;
            veri.volumeLayerMask = anaVeri.volumeLayerMask;
            var alan = typeof(UniversalAdditionalCameraData).GetField("m_RendererIndex", BindingFlags.Instance | BindingFlags.NonPublic);
            if (alan != null) veri.SetRenderer((int)alan.GetValue(anaVeri));
            anaPost = anaVeri.renderPostProcessing;
            anaVeri.renderPostProcessing = false;
        }
        // oyuncu kamerası kapanmaz (Camera.main okuyan kodlar var), hiçbir şey çizmez
        anaMaske = anaKam.cullingMask;
        anaKam.cullingMask = 0;
    }

    void HacimKur()
    {
        var go = new GameObject("SonMermiHacim");
        var veri = kam.GetUniversalAdditionalCameraData();
        int maske = veri != null ? veri.volumeLayerMask.value : 1;
        int katman = 0;
        for (int i = 0; i < 32; i++) if ((maske & (1 << i)) != 0) { katman = i; break; }
        go.layer = katman;
        hacim = go.AddComponent<Volume>();
        hacim.isGlobal = true;
        hacim.priority = 500f;
        hacim.weight = 0f;
        // sahnenin o anki değerleri: üstüne yazınca sahne pozlaması sıfırlanıp görüntü kararıyordu
        var yigin = VolumeManager.instance.stack;
        var temelRenk = yigin != null ? yigin.GetComponent<ColorAdjustments>() : null;
        var temelV = yigin != null ? yigin.GetComponent<Vignette>() : null;
        bool renkAcik = temelRenk != null && temelRenk.active;
        temelPoz = renkAcik ? temelRenk.postExposure.value : 0f;
        temelKontrast = renkAcik ? temelRenk.contrast.value : 0f;
        temelDoygunluk = renkAcik ? temelRenk.saturation.value : 0f;
        temelVinyet = temelV != null && temelV.active ? temelV.intensity.value : 0f;
        profil = ScriptableObject.CreateInstance<VolumeProfile>();
        renk = profil.Add<ColorAdjustments>(true);
        renk.saturation.Override(temelDoygunluk - 40f); renk.contrast.Override(temelKontrast + 10f); renk.postExposure.Override(temelPoz + 0.3f);
        if (renkAcik) renk.colorFilter.Override(temelRenk.colorFilter.value);
        vinyet = profil.Add<Vignette>(true);
        vinyet.intensity.Override(Vinyet(0f)); vinyet.smoothness.Override(0.5f); vinyet.color.Override(Color.black);
        renkSapmasi = profil.Add<ChromaticAberration>(true);
        renkSapmasi.intensity.Override(0.25f);
        mercek = profil.Add<LensDistortion>(true);
        mercek.intensity.Override(0f);
        alan = profil.Add<DepthOfField>(true);
        alan.mode.Override(DepthOfFieldMode.Bokeh);
        alan.focusDistance.Override(1f); alan.aperture.Override(11f); alan.focalLength.Override(35f);
        gren = profil.Add<FilmGrain>(true);
        gren.type.Override(FilmGrainLookup.Thin1); gren.intensity.Override(0.22f);
        hacim.profile = profil;
    }

    // oyun arayüzü (HUD, nişangâh, dürbün, zombi can çubukları) saydam; tuvali kapatmak olmaz (bazı kodlar yazı.canvas'a bakıyor)
    void TuvalleriGizle()
    {
        foreach (Canvas c in FindObjectsOfType<Canvas>())
        {
            if (!c.isRootCanvas || !c.enabled) continue;
            CanvasGroup grup = c.GetComponent<CanvasGroup>();
            var g = new GizliTuval { eklendi = grup == null };
            g.grup = grup != null ? grup : c.gameObject.AddComponent<CanvasGroup>();
            g.alfa = g.grup.alpha;
            g.grup.alpha = 0f;
            tuvaller.Add(g);
        }
    }

    void ArayuzKur()
    {
        var go = new GameObject("SonMermiArayuz", typeof(RectTransform));
        tuval = go.AddComponent<Canvas>();
        tuval.renderMode = RenderMode.ScreenSpaceOverlay;
        tuval.sortingOrder = 900;
        var olcek = go.AddComponent<CanvasScaler>();
        olcek.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        olcek.referenceResolution = new Vector2(1920f, 1080f);
        olcek.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        var rt = (RectTransform)go.transform;
        TMP_FontAsset font = gm.EnemyCounter != null ? gm.EnemyCounter.font : TMP_Settings.defaultFontAsset;

        flas = Resim(rt, "Flas", new Color(0.92f, 0.96f, 1f, 0f)); Ger(flas.rectTransform);
        ustBant = Bant(rt, "UstBant", true);
        altBant = Bant(rt, "AltBant", false);
        etiket = Yazi(ustBant, "Etiket", Dil.T("SON MERMİ"), font, 24f, new Color(1f, 0.69f, 0.12f, 0f), new Vector2(0f, -BantBoyu * 0.5f), new Vector2(800f, 34f), TextAlignmentOptions.Center);
        etiket.characterSpacing = 18f;
        etiket.fontStyle = FontStyles.Bold;
        silahYazi = Yazi(altBant, "Silah", Dil.T(SilahAdi(silah)), font, 20f, new Color(0.62f, 0.68f, 0.76f, 0f), new Vector2(-660f, BantBoyu * 0.5f), new Vector2(400f, 30f), TextAlignmentOptions.MidlineLeft);
        silahYazi.characterSpacing = 10f;
        mesafeYazi = Yazi(altBant, "Mesafe", "", font, 30f, new Color(0.92f, 0.96f, 1f, 0f), new Vector2(660f, BantBoyu * 0.5f), new Vector2(400f, 40f), TextAlignmentOptions.MidlineRight);
        mesafeYazi.characterSpacing = 6f;
        sonEtiket = Yazi(altBant, "SonEtiket", Dil.T("SON DÜŞMAN DÜŞTÜ"), font, 22f, new Color(1f, 0.69f, 0.12f, 0f), new Vector2(0f, BantBoyu * 0.5f), new Vector2(900f, 30f), TextAlignmentOptions.Center);
        sonEtiket.characterSpacing = 14f;
        sonEtiket.fontStyle = FontStyles.Bold;
        var b = Yazi(rt, "Baslik", "", font, 110f, Color.white, new Vector2(0f, 250f), new Vector2(1600f, 130f), TextAlignmentOptions.Center);
        b.fontStyle = FontStyles.Bold;
        b.characterSpacing = 22f;
        b.outlineWidth = 0.18f;
        b.outlineColor = new Color32(0, 0, 0, 200);
        baslik = b.gameObject.AddComponent<HarfSlam>();
        baslik.ust = new Color32(255, 228, 150, 255);
        baslik.alt = new Color32(240, 150, 40, 255);
        baslik.gecikme = 0.06f;
        baslik.inis = 0.2f;
        baslik.baslangicOlcegi = 2.8f;
        baslik.saat = () => t;
        bilgi = Yazi(rt, "Bilgi", "", font, 24f, new Color(0.9f, 0.94f, 1f, 0f), new Vector2(0f, 168f), new Vector2(1400f, 34f), TextAlignmentOptions.Center);
        bilgi.characterSpacing = 12f;
        perde = Resim(rt, "Perde", new Color(0f, 0f, 0f, 0f)); Ger(perde.rectTransform);
    }

    static string SilahAdi(SilahTemel s)
    {
        if (s is Pompalı) return "POMPALI";
        if (s is Magnum) return "MAGNUM";
        if (s is Sniper) return "SNIPER";
        if (s is Ak47) return "KELEŞ";
        return string.IsNullOrEmpty(s.SilahAdı) ? "" : s.SilahAdı.ToUpperInvariant();
    }

    void SesKur()
    {
        dinleyici = FindObjectOfType<AudioListener>();
        if (dinleyici != null)
        {
            suzgec = dinleyici.GetComponent<AudioLowPassFilter>();
            suzgecEklendi = suzgec == null;
            if (suzgecEklendi) suzgec = dinleyici.gameObject.AddComponent<AudioLowPassFilter>();
            else suzgecKesim0 = suzgec.cutoffFrequency;
            suzgec.cutoffFrequency = 22000f;
        }
        var k = SesKutuphanesi.Al();
        AudioSource Kaynak(string yol, float ses)
        {
            var klip = Resources.Load<AudioClip>(yol);
            if (klip == null) return null;
            var a = gameObject.AddComponent<AudioSource>();
            a.clip = klip;
            a.volume = ses;
            a.playOnAwake = false;
            a.spatialBlend = 0f;
            a.priority = 0;
            a.dopplerLevel = 0f;
            // dünya boğuk (dinleyicideki süzgeç), bunlar net
            a.bypassListenerEffects = true;
            a.ignoreListenerPause = true;
            if (k != null) a.outputAudioMixerGroup = k.efektGrubu;
            return a;
        }
        sesDonma = Kaynak("Zafer/sonmermi_donma", 0.95f);
        sesUcus = Kaynak("Zafer/sonmermi_ucus", 0f);
        sesIsabet = Kaynak("Zafer/sonmermi_isabet", 1f);
        sesSting = Kaynak("Zafer/zafer_sting", 0.9f);
        if (sesDonma != null) sesDonma.Play();
    }

    // ---------------- görseller ----------------
    void GorselleriKur()
    {
        ekKaynak = Resources.Load<Material>("Efektler/Malzeme/NamluYildiz_Ek");
        DokulariHazirla();
        mermiKok = new GameObject("SonMermi").transform;
        govdeMalzeme = MetalMalzeme(tur == "magnum" || tur == "sacma" ? new Color(0.52f, 0.53f, 0.56f) : new Color(0.82f, 0.5f, 0.27f),
                                    tur == "sacma" ? 0.55f : 0.85f, tur == "sacma" ? 0.55f : 0.8f);
        if (tur != "sacma")
        {
            // magnum: kurşun, yarı düz burun; tüfek / sniper bakır gömlek
            Vector2[] p = tur == "sniper" ? SniperProfili : tur == "magnum" ? MagnumProfili : TufekProfili;
            var m = Parca("Govde", Torna(p, 28, true), govdeMalzeme);
            m.SetParent(mermiKok, false);
            mermiler.Add(m);
            izler.Add(Iz("Iz", 1f));
        }
        // arkasında ısınmış hava parıltısı
        sicaklik = Bilboard("Sicaklik", noktaDoku, new Color(1f, 0.55f, 0.25f, 0.55f));
        // namlu ağzı yıldızı (oyunun kendi alev dokusu)
        namluYildiz = Bilboard("NamluYildiz", ekKaynak != null ? ekKaynak.GetTexture("_BaseMap") as Texture2D : noktaDoku, new Color(1f, 0.82f, 0.55f, 0.95f));
        namluYildiz.position = namlu;
        carpmaFlas = Bilboard("CarpmaFlas", noktaDoku, new Color(1f, 0.92f, 0.85f, 0f));
        carpmaFlas.position = hedef;
        carpmaFlas.gameObject.SetActive(false);
        carpmaHalka = Bilboard("CarpmaHalka", halkaDoku, new Color(0.85f, 0.92f, 1f, 0f));
        carpmaHalka.position = hedef;
        carpmaHalka.rotation = Quaternion.LookRotation(yon);
        carpmaHalka.gameObject.SetActive(false);

        anaIsik = Isik("MermiIsik", new Color(1f, 0.92f, 0.82f), 0.6f, 1.6f);
        dolguIsik = Isik("MermiDolgu", new Color(0.55f, 0.7f, 1f), 0.45f, 0.9f);
        namluIsik = Isik("NamluIsik", new Color(1f, 0.72f, 0.4f), 1.1f, 1f);
        namluIsik.transform.position = namlu + yon * 0.15f;
        carpmaIsik = Isik("CarpmaIsik", new Color(1f, 0.78f, 0.62f), 3f, 0f);
        carpmaIsik.transform.position = hedef - yon * 0.25f;
        carpmaIsik.enabled = false;
        cesetIsik = Isik("CesetIsik", new Color(0.82f, 0.88f, 1f), 7f, 0f);
        cesetIsik.type = LightType.Spot;
        cesetIsik.spotAngle = 75f;
        cesetIsik.innerSpotAngle = 35f;
        cesetIsik.enabled = false;
    }

    Material govdeMalzeme;

    // pompalı: bütün saçmalar toplandıktan sonra (ilk Update)
    void SacmalariKur()
    {
        if (tur != "sacma" || mermiler.Count > 0) return;
        sacmaHedef.Clear();
        foreach (var i in isabetler) sacmaHedef.Add(i.nokta);
        Mesh kure = Torna(KureProfili(0.0042f, 10), 14, false);
        for (int i = 0; i < sacmaHedef.Count; i++)
        {
            mermiler.Add(Parca("Sacma" + i, kure, govdeMalzeme));
            izler.Add(Iz("SacmaIz" + i, 0.5f));
        }
        carpmaFlas.position = hedef;
        carpmaHalka.position = hedef;
        carpmaHalka.rotation = Quaternion.LookRotation(yon);
        carpmaIsik.transform.position = hedef - yon * 0.25f;
    }

    // 7.62x39 bakır gömlekli, kayık kuyruk (z: kuyruktan uca, r: yarıçap; metre)
    static readonly Vector2[] TufekProfili =
    {
        new Vector2(0f, 0f), new Vector2(0f, 0.0029f), new Vector2(0.0025f, 0.0039f), new Vector2(0.012f, 0.0039f), new Vector2(0.016f, 0.0037f),
        new Vector2(0.020f, 0.003f), new Vector2(0.024f, 0.0017f), new Vector2(0.0268f, 0.0003f), new Vector2(0.0268f, 0f)
    };
    // uzun, sivri keskin nişancı mermisi
    static readonly Vector2[] SniperProfili =
    {
        new Vector2(0f, 0f), new Vector2(0f, 0.0027f), new Vector2(0.0045f, 0.0039f), new Vector2(0.015f, 0.0039f), new Vector2(0.020f, 0.0036f),
        new Vector2(0.025f, 0.0026f), new Vector2(0.029f, 0.0012f), new Vector2(0.031f, 0.0002f), new Vector2(0.031f, 0f)
    };
    // .44 kalın, yarı düz burun
    static readonly Vector2[] MagnumProfili =
    {
        new Vector2(0f, 0f), new Vector2(0f, 0.0054f), new Vector2(0.010f, 0.0054f), new Vector2(0.0105f, 0.0047f), new Vector2(0.0145f, 0.0041f),
        new Vector2(0.0175f, 0.003f), new Vector2(0.019f, 0.0012f), new Vector2(0.019f, 0f)
    };

    static Vector2[] KureProfili(float r, int n)
    {
        var p = new Vector2[n + 1];
        for (int k = 0; k <= n; k++) { float a = Mathf.PI * k / n; p[k] = new Vector2(-r * Mathf.Cos(a), r * Mathf.Sin(a)); }
        return p;
    }

    // profili z ekseni etrafında döndürür; yiv: gövdede 6 yiv izi (dönüş parıltıdan okunsun)
    Mesh Torna(Vector2[] p, int dilim, bool yiv)
    {
        var vs = new List<Vector3>(); var ns = new List<Vector3>(); var tr = new List<int>();
        float rMax = 0f;
        foreach (var q in p) rMax = Mathf.Max(rMax, q.y);
        for (int i = 0; i < p.Length; i++)
        {
            Vector2 a = p[Mathf.Max(0, i - 1)], b = p[Mathf.Min(p.Length - 1, i + 1)];
            Vector2 te = b - a;
            if (te.sqrMagnitude < 1e-14f) te = new Vector2(1f, 0f);
            te.Normalize();
            float nr = te.x, nz = -te.y;
            bool govde = yiv && p[i].y > rMax * 0.97f;
            for (int j = 0; j <= dilim; j++)
            {
                float aci = j / (float)dilim * Mathf.PI * 2f;
                float r = p[i].y * (govde && Mathf.Repeat(aci / (Mathf.PI * 2f) * 6f, 1f) < 0.28f ? 0.955f : 1f);
                float c = Mathf.Cos(aci), s = Mathf.Sin(aci);
                vs.Add(new Vector3(c * r, s * r, p[i].x));
                ns.Add(new Vector3(c * nr, s * nr, nz).normalized);
            }
        }
        for (int i = 0; i < p.Length - 1; i++)
            for (int j = 0; j < dilim; j++)
            {
                int a0 = i * (dilim + 1) + j, a1 = a0 + 1, b0 = a0 + dilim + 1, b1 = b0 + 1;
                tr.Add(a0); tr.Add(a1); tr.Add(b0);
                tr.Add(a1); tr.Add(b1); tr.Add(b0);
            }
        var m = new Mesh { name = "SonMermiAg" };
        m.SetVertices(vs); m.SetNormals(ns); m.SetTriangles(tr, 0); m.RecalculateBounds();
        agler.Add(m);
        return m;
    }

    Transform Parca(string ad, Mesh ag, Material mat)
    {
        var go = new GameObject(ad);
        go.AddComponent<MeshFilter>().sharedMesh = ag;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        return go.transform;
    }

    Material MetalMalzeme(Color c, float metal, float parlaklik)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        Material m = null;
        if (sh != null) m = new Material(sh);
        else
        {
            var r = silah.GetComponentInChildren<Renderer>();
            if (r != null && r.sharedMaterial != null) m = new Material(r.sharedMaterial);
        }
        if (m == null) m = new Material(Shader.Find("Sprites/Default"));
        foreach (string k in new[] { "_NORMALMAP", "_METALLICSPECGLOSSMAP", "_EMISSION", "_OCCLUSIONMAP", "_PARALLAXMAP", "_DETAIL_MULX2" }) m.DisableKeyword(k);
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", null);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", parlaklik);
        malzemeler.Add(m);
        return m;
    }

    Material EkMalzeme(Texture2D doku, Color c)
    {
        if (ekKaynak == null) return null;
        var m = new Material(ekKaynak) { name = "SonMermiEk" };
        if (doku != null) m.SetTexture("_BaseMap", doku);
        m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
        malzemeler.Add(m);
        return m;
    }

    Transform Bilboard(string ad, Texture2D doku, Color c)
    {
        var go = new GameObject(ad);
        go.AddComponent<MeshFilter>().sharedMesh = Dortgen();
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = EkMalzeme(doku, c);
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        if (mr.sharedMaterial == null) mr.enabled = false;
        return go.transform;
    }

    LineRenderer Iz(string ad, float kalinlik)
    {
        var go = new GameObject(ad);
        var lr = go.AddComponent<LineRenderer>();
        lr.positionCount = 2;
        lr.useWorldSpace = true;
        lr.textureMode = LineTextureMode.Stretch;
        lr.alignment = LineAlignment.View;
        lr.numCapVertices = 2;
        lr.shadowCastingMode = ShadowCastingMode.Off;
        lr.receiveShadows = false;
        lr.sharedMaterial = EkMalzeme(cizgiDoku, new Color(1f, 0.86f, 0.7f, 1f));
        if (lr.sharedMaterial == null) lr.enabled = false;
        lr.widthCurve = new AnimationCurve(new Keyframe(0f, 0.002f * kalinlik), new Keyframe(1f, 0.016f * kalinlik));
        var gr = new Gradient();
        gr.SetKeys(new[] { new GradientColorKey(new Color(0.7f, 0.85f, 1f), 0f), new GradientColorKey(new Color(1f, 0.85f, 0.65f), 1f) },
                   new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.18f, 0.6f), new GradientAlphaKey(0.55f, 1f) });
        lr.colorGradient = gr;
        return lr;
    }

    Light Isik(string ad, Color c, float menzil, float guc)
    {
        var go = new GameObject(ad);
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = c;
        l.range = menzil;
        l.intensity = guc;
        l.shadows = LightShadows.None;
        l.renderMode = LightRenderMode.ForcePixel;
        return l;
    }

    static Mesh Dortgen()
    {
        if (dortgen != null) return dortgen;
        var m = new Mesh { name = "SonMermiDortgen" };
        m.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) };
        m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
        m.colors = new[] { Color.white, Color.white, Color.white, Color.white };
        m.triangles = new[] { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 };
        m.RecalculateBounds();
        dortgen = m;
        return m;
    }

    static void DokulariHazirla()
    {
        if (halkaDoku == null) halkaDoku = Doku(128, 128, (u, v) =>
        {
            float r = Mathf.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f)) * 2f;
            return Mathf.Exp(-Mathf.Pow((r - 0.78f) / 0.07f, 2f)) + 0.06f * Mathf.Clamp01(1f - r);
        });
        if (noktaDoku == null) noktaDoku = Doku(64, 64, (u, v) =>
        {
            float r = Mathf.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f)) * 2f;
            return Mathf.Pow(Mathf.Clamp01(1f - r), 2.2f);
        });
        if (cizgiDoku == null) cizgiDoku = Doku(128, 16, (u, v) => Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(v - 0.5f) * 2f), 1.8f));
    }

    static Texture2D Doku(int w, int h, Func<float, float, float> alfa)
    {
        var tx = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "SonMermiDoku" };
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(alfa((x + 0.5f) / w, (y + 0.5f) / h)) * 255f));
        tx.SetPixels32(px);
        tx.Apply(false, true);
        return tx;
    }

    // ---------------- zaman ----------------
    void Update()
    {
        float dt = TestAdimi > 0f ? TestAdimi : Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        t += dt;
        if (bitti) { Acil(dt); return; }
        try
        {
            if (!isabetIslendi && isabetler.Count != yolSayisi) YolKur();
            SacmalariKur();
            Uygula(dt);
        }
        catch (Exception e)
        {
            Debug.LogWarning("Son mermi kamerasi hatasi, kapaniyor: " + e);
            if (!isabetIslendi) IsabetiIsle();
            Bitir();
        }
    }

    static float Yum(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
    static float Ara(float x, float a, float b) => Yum((x - a) / (b - a));
    static float Cikis(float x) { x = Mathf.Clamp01(x); return 1f - (1f - x) * (1f - x) * (1f - x); }

    float Vinyet(float ek) => Mathf.Max(temelVinyet, 0.32f) + ek;

    // mermi yolda ne kadar ilerledi (m): namlunun içinden (-2 cm) ağır ağır çıkar, hızlanır, son metrelerde ağırlaşıp gövdeye girer (çarpmadan sonra birkaç cm daha)
    const float SCikis = 0.16f, CikisHizi = 2f * (SCikis + 0.02f) / (TGiris - 0.12f);
    const float UcusAkisi = 0.15f, UcusAkisiYakin = 0.07f;
    float SonHizBas => sonBolum * 1.45f / tSon;
    float Yol(float zaman)
    {
        if (zaman < TGiris) { float c = Mathf.Clamp01((zaman - 0.12f) / (TGiris - 0.12f)); return -0.02f + (SCikis + 0.02f) * c * c; }
        float a = zaman - TGiris;
        float d = Mathf.Max(0.05f, mesafe - sonBolum - SCikis);
        if (a < tHizli)
        {
            // hermite: namludan çıkış hızıyla başlar, SonHizBas varış
            float x = a / tHizli, x2 = x * x, x3 = x2 * x;
            return SCikis + d * (3f * x2 - 2f * x3) + Mathf.Min(CikisHizi * tHizli, d) * (x - 2f * x2 + x3) + Mathf.Min(SonHizBas * tHizli, d) * (x3 - x2);
        }
        float y = (a - tHizli) / tSon;
        float bas = SCikis + d;
        float son = mesafe - bas;
        // ağır yaklaşma; y>1 gövdenin içine
        if (y <= 1f) return bas + son * (0.55f * y + 0.45f * (1f - (1f - y) * (1f - y)));
        return mesafe + (y - 1f) * son * 0.55f;
    }

    float HizliOran => Mathf.Clamp01((t - TGiris) / tHizli);
    float SonOran => Mathf.Clamp01((t - TGiris - tHizli) / tSon);

    void Uygula(float dt)
    {
        if (t < tCarpma) Ucus(dt);
        else
        {
            if (!isabetIslendi) IsabetiIsle();
            Olum(dt);
        }
        float bant = Cikis(t / 0.35f);
        ustBant.anchoredPosition = new Vector2(0f, Mathf.Lerp(BantBoyu, 0f, bant));
        altBant.anchoredPosition = new Vector2(0f, Mathf.Lerp(-BantBoyu, 0f, bant));
        hacim.weight = Yum(t / 0.25f);
        HalkalariGuncelle();
    }

    // mermi(ler)i yolun s metresine koyar; dönen mermi, arkasında iz
    Vector3 MermiKoy(float s, float olcek)
    {
        // hedef kıpırdasa da mermi tam zamanında ona varır (mesafe ilk ölçü)
        Vector3 b = Vector3.LerpUnclamped(namlu, hedef, s / mesafe);
        if (tur == "sacma")
        {
            float oran = s / mesafe;
            for (int i = 0; i < mermiler.Count; i++)
            {
                Vector3 h = sacmaHedef[i];
                Vector3 p = Vector3.LerpUnclamped(namlu, h, oran);
                mermiler[i].position = p;
                mermiler[i].localScale = Vector3.one * olcek;
                izler[i].SetPosition(0, Vector3.Lerp(namlu, h, Mathf.Clamp01(oran - 0.45f)));
                izler[i].SetPosition(1, p);
            }
        }
        else
        {
            mermiKok.position = b - yon * (0.012f * olcek);
            mermiKok.rotation = Quaternion.LookRotation(yon, ust) * Quaternion.Euler(0f, 0f, t * 1500f);
            mermiKok.localScale = Vector3.one * olcek;
            izler[0].SetPosition(0, namlu + yon * 0.02f);
            izler[0].SetPosition(1, b - yon * (0.01f * olcek));
            izler[0].widthMultiplier = olcek;
        }
        return b;
    }

    float MermiOlcegi(float s) => tur == "sacma" ? Mathf.Lerp(1f, 2.2f, Ara(s, 0.05f, 1.2f)) : Mathf.Lerp(1f, 2.6f, Ara(s, 0.05f, 1.2f)) * Mathf.Lerp(1f, 0.75f, SonOran);

    // ---- donma + uçuş
    void Ucus(float dt)
    {
        bool tanik = t >= TGiris + tHizli;
        evre = t < TGiris ? "donma" : "ucus";
        // ateş anında zaman donar; mermi yola çıkınca dünya çok ağır akar (zombi yürümeye, yağmur düşmeye devam eder), yakın çekimde daha da ağır
        Time.timeScale = t < TGiris ? 0f : tanik ? UcusAkisiYakin : UcusAkisi * Ara(t, TGiris, TGiris + 0.35f);
        if (t >= TGiris) HedefiIzle();
        float s = Yol(t);
        float hx = HizliOran, sx = SonOran;
        float olcek = MermiOlcegi(s);
        Vector3 b = MermiKoy(s, olcek);
        // hava halkaları: mermi arkasında sırayla, büyüyüp söner
        if (t > TGiris * 0.6f && t - sonHalka > (tanik ? 0.1f : 0.075f)) { HalkaBirak(b - yon * (0.015f * olcek), olcek); sonHalka = t; }

        // kamera: oyuncu gözü -> namlunun yanı -> merminin yanında takip -> (kesme) girişi yandan gören tanık
        Poz kp;
        Poz pa = NamluPoz();
        if (t < TGiris)
        {
            Poz p0 = new Poz { pos = kam0Pos, rot = kam0Rot, fov = kam0Fov };
            kp = Poz.Karis(p0, pa, Ara(t, 0.05f, TGiris));
        }
        else if (!tanik)
        {
            Poz pf = TakipPoz(b, hx, olcek, dt);
            // 14.12: takip yola 30 derece bakıyor; namludan geçiş süreye bağlı (0.35 sn), kısa atışta 4-6 karede 30 derece savruluyordu
            float gecis = Ara(t - TGiris, 0f, NamluGecis);
            kp = gecis < 1f ? Poz.Karis(pa, pf, gecis) : pf;
        }
        else
        {
            // 14.12 bakış mermiyle giriş arasında: mermi gelirken ikisi de kadrajda, kadraj sona doğru daralır
            Vector3 bak = TanikBakis(b);
            // zombi ağır çekimde kıpırdıyor: tanık yeri onunla gider, gövdeye / engele girerse dışarıda tutulur
            Vector3 tp = GuvenliYer(tanikPos + (hedef - tanikPos) * (0.08f * Yum(sx)), 0.15f, 0.32f * boyOlcu);
            kp = Poz.Bak(tp, bak, Mathf.Lerp(TanikFov0, TanikFov1, Yum(sx)));
        }
        // irkilme: donmanın ilk anı
        kp.pos += (UnityEngine.Random.insideUnitSphere * 0.004f) * Mathf.Exp(-t / 0.12f);
        KameraKoy(kp);

        // mermi ışıkları kameraya göre
        Vector3 kamYon = (kam.transform.position - b).normalized;
        anaIsik.transform.position = b + kamYon * 0.1f + ust * 0.05f;
        anaIsik.intensity = Mathf.Lerp(0.4f, 1.6f, Ara(s, 0.2f, 1f));
        dolguIsik.transform.position = b - sag * 0.08f + ust * 0.03f;
        sicaklik.position = b - yon * (0.03f * olcek);
        sicaklik.rotation = Quaternion.LookRotation(sicaklik.position - kam.transform.position);
        sicaklik.localScale = Vector3.one * (0.035f * olcek);
        // namlu yıldızı ve namlu ışığı söner
        float ny = 1f - Ara(t, 0.15f, 0.85f);
        namluYildiz.localScale = Vector3.one * Mathf.Lerp(0.03f, 0.14f, ny);
        namluYildiz.rotation = Quaternion.LookRotation(namluYildiz.position - kam.transform.position) * Quaternion.Euler(0f, 0f, 17f);
        RenkAlfa(namluYildiz, 0.95f * ny);
        namluIsik.intensity = 1f * ny;
        namluIsik.enabled = ny > 0.01f;
        // oyuncunun silahı / kolları: namlu çekiminde görünür (mermi namlu ağzından çıksın), kamera namluyu geçince gizlenir
        // (tanık açısında uzakta havada süzülen kol görünmesin)
        if (!silahlarGizli && t > TGiris && hx > 0.1f) SilahlariGizle();

        // post: donma darbesi; uçuşta odak mermide, sona doğru zombiye kayar; tanıkta baş net, arka plan bulanık
        mercek.intensity.Override(-0.32f * Mathf.Exp(-t / 0.22f));
        renkSapmasi.intensity.Override(0.22f + 0.5f * Mathf.Exp(-t / 0.2f));
        renk.saturation.Override(temelDoygunluk - 40f);
        vinyet.intensity.Override(Vinyet(0f));
        float kamMermi = Vector3.Distance(kam.transform.position, b), kamHedef = Vector3.Distance(kam.transform.position, hedef);
        if (!tanik)
        {
            alan.focusDistance.Override(Mathf.Max(0.1f, Mathf.Lerp(kamMermi, kamHedef, Ara(hx, 0.72f, 1f))));
            alan.aperture.Override(16f);
            alan.focalLength.Override(30f);
        }
        else
        {
            alan.focusDistance.Override(Mathf.Max(0.3f, kamHedef));
            alan.aperture.Override(5.6f);
            alan.focalLength.Override(50f);
        }

        // arayüz (tanığa kesmede kısa beyaz vuruş)
        float kesme = tanik ? 0.12f * Mathf.Exp(-(t - TGiris - tHizli) / 0.06f) : 0f;
        flas.color = new Color(0.92f, 0.96f, 1f, Mathf.Max(0.5f * Mathf.Exp(-t / 0.09f), kesme));
        etiket.color = new Color(1f, 0.69f, 0.12f, Ara(t, 0.2f, 0.5f));
        float yaziA = Ara(t, 0.35f, 0.65f);
        silahYazi.color = new Color(0.62f, 0.68f, 0.76f, 0.85f * yaziA);
        mesafeYazi.color = new Color(0.92f, 0.96f, 1f, yaziA);
        mesafeYazi.text = Dil.F("{0:0.0} M", Mathf.Max(0f, mesafe - s));

        // ses: dünya boğulur, mermi ıslığı yükselir; son metrelerde ağırlaşır
        if (suzgec != null) suzgec.cutoffFrequency = Mathf.Lerp(22000f, 650f, Ara(t, 0f, 0.2f));
        if (sesUcus != null)
        {
            if (!sesUcus.isPlaying && t > TGiris - 0.12f) sesUcus.Play();
            sesUcus.volume = 0.85f * Ara(t, TGiris - 0.12f, TGiris + 0.15f);
            sesUcus.pitch = tanik ? Mathf.Lerp(1.2f, 0.9f, sx) : Mathf.Lerp(0.92f, 1.2f, hx);
        }
    }

    // namlu çekimi: namlunun arka çaprazından ileri bakar; namlu ağzı sağ altta, zombi ilerde, mermi namludan çıkıp ona doğru uzaklaşır.
    // kamera silahla göz arasındaki tarafta (silahın gövdesi / kollar arkada kalır); yandan bakınca mermi namludan değil yandan çıkıyor gibi duruyordu
    Poz NamluPoz()
    {
        float yan = Vector3.Dot(namlu - kam0Pos, sag) >= 0f ? -1f : 1f;
        Vector3 pos = namlu - yon * 0.45f + sag * (0.16f * yan) + ust * 0.07f;
        // 14.12 o yan duvara / dekora yaslıysa öbür yan
        if (!KameraBos(pos, 0.05f, 0.1f))
        {
            Vector3 ters = namlu - yon * 0.45f - sag * (0.16f * yan) + ust * 0.07f;
            if (KameraBos(ters, 0.05f, 0.1f)) pos = ters;
        }
        Vector3 fark = pos - namlu;
        if (Physics.SphereCast(namlu, 0.04f, fark.normalized, out RaycastHit h, fark.magnitude, engelMaskesi, QueryTriggerInteraction.Ignore))
            pos = namlu + fark.normalized * Mathf.Max(0.12f, h.distance - 0.03f);
        return Poz.Bak(pos, namlu + yon * 0.8f, 46f);
    }

    // merminin arkasından, hafif yandan-üstten izler; bakış yolun ilerisinde (hedef ortaya yakın, mermi alt üçte birde, nereye gittiği okunur).
    // 14.12: 13 cm × ölçek çok içerideydi (mermi ekranı kaplıyordu) ve duvar dibinde kamera 5 cm'ye çöküyordu: artık 0.3-0.4 m geride;
    // istenen yan kapalıysa (duvar, dekor, zombi) kamera mermi ekseni etrafında açık yana yumuşakça döner
    float takipAci = float.NaN, takipAciHiz;
    static readonly float[] TakipSapma = { 0f, 30f, -30f, 60f, -60f, 90f, -90f, 120f, -120f, 150f, -150f, 180f };

    Vector3 TakipYeri(Vector3 b, float aci, float geri, float yanUz)
    {
        float a = aci * Mathf.Deg2Rad;
        return b - yon * geri + (sag * Mathf.Cos(a) + ust * Mathf.Sin(a)) * yanUz;
    }

    // 14.12 (Fable): yola 25-75 derece açıyla bakılır, tam arkadan yön okunmuyordu. kamera merminin arka-yanında (yatay ağırlıklı), bakış mermiyle
    // hedef arasında yolla 30 derece: mermi kadraj ortasına yakın, hedef yan tarafta, iz ekranı çaprazlama keser
    const float TakipBakisAcisi = 30f;
    public const float NamluGecis = 0.35f;

    Poz TakipPoz(Vector3 b, float x, float olcek, float dt)
    {
        float k = Mathf.Lerp(1f, olcek, 0.5f);
        float geri = 0.34f * k, yanUz = 0.24f * k;
        float a0 = Mathf.Lerp(16f, 8f, x);
        float istenen = yorungeYon >= 0f ? a0 : 180f - a0;
        float hedefAci = istenen;
        foreach (float s in TakipSapma)
        {
            Vector3 p = TakipYeri(b, istenen + s, geri, yanUz);
            if (KameraBos(p, 0.06f, 0.12f) && GorusAcik(p, b, false)) { hedefAci = istenen + s; break; }
        }
        takipAci = float.IsNaN(takipAci) ? hedefAci : Mathf.SmoothDampAngle(takipAci, hedefAci, ref takipAciHiz, 0.1f, Mathf.Infinity, Mathf.Max(dt, 1e-4f));
        float olc = 1f;
        Vector3 pos = TakipYeri(b, takipAci, geri, yanUz);
        // dönerken arada kapalı yerden geçmesin: mermiye doğru kısalır (açı aynı kalır)
        if (!KameraBos(pos, 0.06f, 0.12f))
            foreach (float u in new[] { 0.75f, 0.5f, 0.3f })
            {
                Vector3 p = TakipYeri(b, takipAci, geri * u, yanUz * u);
                if (KameraBos(p, 0.05f, 0.1f)) { pos = p; olc = u; break; }
            }
        pos = GuvenliYer(pos, 0.05f, 0.1f);
        // bakış noktası yol üstünde: kameradan yola 30 derece
        float ileri = Mathf.Max(0.04f, yanUz * olc / Mathf.Tan(TakipBakisAcisi * Mathf.Deg2Rad) - geri * olc);
        return Poz.Bak(pos, b + yon * ileri, 50f, yorungeYon * Mathf.Lerp(-4f, 3f, x));
    }

    float boyOlcu = 1f;

    // iri düşmanda (boss, dev) kamera gövdenin içine düşmesin; tanık ve ölüm yörüngesi buna göre
    void BoyOlcuHesapla()
    {
        boyOlcu = 1f;
        if (dusman == null) return;
        Bounds g = dusman.GovdeSiniri;
        boyOlcu = Mathf.Max(1f, Mathf.Max(g.extents.x, g.extents.z) * 3f / 1.45f);
    }

    // girişi yandan görecek yer (14.12): yol çevresinde açı / uzaklık / yükseklik adayları puanlanır. kamera duvarın, dekorun, zombinin (vurulan dahil)
    // içinde olmaz, gövdeye en az 0.4 m (iri düşmanda ölçekli) kalır, girişi ve yolun son yarım metresini açıkça görür
    // açı: hedeften kameraya yatay yönün atıcı yönüyle yaptığı açı (0 = atıcının arkası, 90 = tam yan). 14.12 (Fable): bakış ile yol arası 25-75 derece,
    // mermi (tanığın başında) ile giriş birlikte kadrajda; hiçbir aday tutmazsa sinematik yok (kötü açı gösterilmez)
    static readonly float[] TanikAci = { 45f, 55f, 35f, 62f, 28f, 70f };
    static readonly float[] TanikUzak = { 1.45f, 1.2f, 1.75f, 2.2f, 0.95f };
    static readonly float[] TanikYuk = { 0.06f, 0.3f, -0.12f, 0.6f };
    public const float TanikFov0 = 46f, TanikFov1 = 34f;
    public static bool TestAdayYok;

    class AdayYok : Exception { }

    // tanık evresinde bakış: mermiyle giriş arası (mermi gelirken ikisi de kadrajda)
    Vector3 TanikBakis(Vector3 mermi) => Vector3.Lerp(mermi, hedef - yon * 0.06f, 0.5f);

    bool TanikUygun(Vector3 p, float pay)
    {
        if (!KameraBos(p, 0.2f, pay)) return false;
        Vector3 giris = hedef - yon * 0.08f;
        if (!GorusAcik(p, giris, true)) return false;
        // tanığın başı, ortası, sonu: mermi görünür, yol açısı 25-75 (5 derece pay), mermi ile giriş aynı kadrajda
        foreach (float oran in new[] { 1f, 0.5f, 0.04f })
        {
            Vector3 m = hedef - yon * (sonBolum * oran);
            if (oran > 0.3f && !GorusAcik(p, m, true)) return false;
            Vector3 bak = TanikBakis(m) - p;
            float aci = Vector3.Angle(bak, yon);
            if (aci < 30f || aci > 70f) return false;
            float fov = Mathf.Lerp(TanikFov0, TanikFov1, 1f - oran);
            float yariY = Mathf.Atan(Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * 16f / 9f) * Mathf.Rad2Deg;
            if (Vector3.Angle(bak, m - p) > yariY - 6f || Vector3.Angle(bak, giris - p) > yariY - 6f) return false;
        }
        return true;
    }

    bool TanikSec()
    {
        BoyOlcuHesapla();
        if (TestAdayYok) return false;
        // yolun yatay yönü (sag yatay; dik atışta da tanımlı)
        Vector3 f = Vector3.Cross(sag, Vector3.up).normalized;
        bool zv = Physics.Raycast(hedef + Vector3.up * 0.3f, Vector3.down, out RaycastHit zh, 4f, engelMaskesi, QueryTriggerInteraction.Ignore);
        float pay = 0.4f * boyOlcu;
        float enIyi = float.MaxValue;
        Vector3 sec = Vector3.zero;
        for (int yi = 0; yi < 2; yi++)
        {
            float yan = yi == 0 ? 1f : -1f;
            for (int ai = 0; ai < TanikAci.Length; ai++)
                for (int ui = 0; ui < TanikUzak.Length; ui++)
                    for (int hi = 0; hi < TanikYuk.Length; hi++)
                    {
                        float puan = ai * 1.0f + ui * 0.8f + hi * 0.9f + yi * 0.3f;
                        if (puan >= enIyi) continue;
                        Vector3 d = Quaternion.AngleAxis(-yan * TanikAci[ai], Vector3.up) * -f;
                        Vector3 p = hedef + d * (TanikUzak[ui] * boyOlcu) + Vector3.up * (TanikYuk[hi] * boyOlcu);
                        if (zv) p.y = Mathf.Max(p.y, zh.point.y + 0.3f);
                        if (!TanikUygun(p, pay)) continue;
                        enIyi = puan; sec = p;
                    }
        }
        if (enIyi == float.MaxValue) return false;
        tanikPos = sec;
        float taraf = Vector3.Dot(tanikPos - hedef, sag);
        yorungeYon = taraf < 0f ? -1f : 1f;
        return true;
    }

    // ---------------- 14.12 kamera güvenliği ----------------
    // kamera hiçbir evrede duvarın, siperin, çarpıştırıcısız dekorun ya da bir zombinin (vurulan dahil) içine girmez; vurulanın gövdesi kemikten
    // kemiğe kapsüllerle ölçülür (düşerken de). kapalı yer bulunursa dışarı itilir, o da olmazsa son temiz yerde kalır
    int kameraMaskesi;
    readonly List<Transform> parcaA = new List<Transform>(), parcaB = new List<Transform>();
    readonly List<float> parcaR = new List<float>();
    Transform kafaKemik, boyunKemik;
    float iskeletOlcek = 1f;
    readonly List<Renderer[]> digerZombiler = new List<Renderer[]>();
    readonly RaycastHit[] isinTampon = new RaycastHit[32];
    Vector3 sonGuvenli;
    bool guvenliVar;

    void GovdeKur(Animator an)
    {
        if (an == null || !an.isHuman) return;
        Transform B(HumanBodyBones k) => an.GetBoneTransform(k);
        Transform kalca = B(HumanBodyBones.Hips), kafa = B(HumanBodyBones.Head), omurga = B(HumanBodyBones.Spine);
        Transform gogusK = B(HumanBodyBones.Chest) != null ? B(HumanBodyBones.Chest) : omurga;
        Transform boyun = B(HumanBodyBones.Neck) != null ? B(HumanBodyBones.Neck) : gogusK;
        if (kalca != null && kafa != null) iskeletOlcek = Mathf.Clamp(Vector3.Distance(kalca.position, kafa.position) / 0.62f, 0.6f, 3f);
        kafaKemik = kafa; boyunKemik = boyun;
        void Ekle(Transform a, Transform b, float r)
        {
            if (a == null || b == null || a == b) return;
            parcaA.Add(a); parcaB.Add(b); parcaR.Add(r * iskeletOlcek);
        }
        Ekle(kalca, omurga, 0.16f); Ekle(omurga, gogusK, 0.17f); Ekle(gogusK, boyun, 0.16f); Ekle(boyun, kafa, 0.07f);
        Ekle(gogusK, B(HumanBodyBones.LeftUpperArm), 0.08f); Ekle(gogusK, B(HumanBodyBones.RightUpperArm), 0.08f);
        Ekle(B(HumanBodyBones.LeftUpperArm), B(HumanBodyBones.LeftLowerArm), 0.07f); Ekle(B(HumanBodyBones.LeftLowerArm), B(HumanBodyBones.LeftHand), 0.06f);
        Ekle(B(HumanBodyBones.RightUpperArm), B(HumanBodyBones.RightLowerArm), 0.07f); Ekle(B(HumanBodyBones.RightLowerArm), B(HumanBodyBones.RightHand), 0.06f);
        Ekle(kalca, B(HumanBodyBones.LeftUpperLeg), 0.1f); Ekle(kalca, B(HumanBodyBones.RightUpperLeg), 0.1f);
        Ekle(B(HumanBodyBones.LeftUpperLeg), B(HumanBodyBones.LeftLowerLeg), 0.09f); Ekle(B(HumanBodyBones.LeftLowerLeg), B(HumanBodyBones.LeftFoot), 0.07f);
        Ekle(B(HumanBodyBones.RightUpperLeg), B(HumanBodyBones.RightLowerLeg), 0.09f); Ekle(B(HumanBodyBones.RightLowerLeg), B(HumanBodyBones.RightFoot), 0.07f);
    }

    Vector3 KafaMerkezi()
    {
        Vector3 k = kafaKemik.position;
        Vector3 d = boyunKemik != null && boyunKemik != kafaKemik ? k - boyunKemik.position : Vector3.up;
        return k + (d.sqrMagnitude > 1e-6f ? d.normalized : Vector3.up) * (0.09f * iskeletOlcek);
    }

    // gövde yüzeyine uzaklık (içerideyse eksi); en yakın eksen noktası itme yönü için
    float GovdeUzak(Vector3 p, out Vector3 eksen)
    {
        eksen = p + Vector3.up;
        if (dusman == null) return 99f;
        float en = 99f;
        for (int i = 0; i < parcaA.Count; i++)
        {
            if (parcaA[i] == null || parcaB[i] == null) continue;
            Vector3 q = EnYakinNokta(p, parcaA[i].position, parcaB[i].position);
            float d = Vector3.Distance(p, q) - parcaR[i];
            if (d < en) { en = d; eksen = q; }
        }
        if (kafaKemik != null)
        {
            Vector3 km = KafaMerkezi();
            float d = Vector3.Distance(p, km) - 0.13f * iskeletOlcek;
            if (d < en) { en = d; eksen = km; }
        }
        if (parcaA.Count == 0)
        {
            Bounds b = dusman.GovdeSiniri;
            float d = b.Contains(p) ? -0.01f : Mathf.Sqrt(b.SqrDistance(p));
            if (d < en) { en = d; eksen = b.center; }
        }
        return en;
    }

    float GovdeUzak(Vector3 p) => GovdeUzak(p, out _);

    // a-b doğru parçası vurulanın gövdesine (pay kadar şişirilmiş) değiyor mu
    bool GovdeKeser(Vector3 a, Vector3 b, float pay)
    {
        if (dusman == null) return false;
        for (int i = 0; i < parcaA.Count; i++)
            if (parcaA[i] != null && parcaB[i] != null && ParcaParcaUzak(a, b, parcaA[i].position, parcaB[i].position) < parcaR[i] + pay) return true;
        if (kafaKemik != null && Vector3.Distance(EnYakinNokta(KafaMerkezi(), a, b), KafaMerkezi()) < 0.13f * iskeletOlcek + pay) return true;
        if (parcaA.Count == 0)
        {
            Vector3 d = b - a;
            float u = d.magnitude;
            if (u > 1e-4f && dusman.GovdeSiniri.IntersectRay(new Ray(a, d / u), out float t) && t < u) return true;
        }
        return false;
    }

    static Vector3 EnYakinNokta(Vector3 p, Vector3 a, Vector3 b)
    {
        Vector3 ab = b - a;
        float l = ab.sqrMagnitude;
        float t = l > 1e-8f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / l) : 0f;
        return a + ab * t;
    }

    // iki doğru parçası arası en kısa uzaklık
    static float ParcaParcaUzak(Vector3 p1, Vector3 q1, Vector3 p2, Vector3 q2)
    {
        Vector3 d1 = q1 - p1, d2 = q2 - p2, r = p1 - p2;
        float a = Vector3.Dot(d1, d1), e = Vector3.Dot(d2, d2), f = Vector3.Dot(d2, r);
        float s, t;
        if (a <= 1e-8f && e <= 1e-8f) return r.magnitude;
        if (a <= 1e-8f) { s = 0f; t = Mathf.Clamp01(f / e); }
        else
        {
            float c = Vector3.Dot(d1, r);
            if (e <= 1e-8f) { t = 0f; s = Mathf.Clamp01(-c / a); }
            else
            {
                float b = Vector3.Dot(d1, d2), den = a * e - b * b;
                s = den > 1e-8f ? Mathf.Clamp01((b * f - c * e) / den) : 0f;
                t = (b * s + f) / e;
                if (t < 0f) { t = 0f; s = Mathf.Clamp01(-c / a); }
                else if (t > 1f) { t = 1f; s = Mathf.Clamp01((b - c) / a); }
            }
        }
        return Vector3.Distance(p1 + d1 * s, p2 + d2 * t);
    }

    // sahnedeki öbür zombiler (yerdeki cesetler dahil): çarpıştırıcısı kapalı olsa da görünen bedenleri sayılır
    void DigerZombileriTopla()
    {
        var set = new HashSet<Dusman>();
        foreach (var x in Dusman.Hepsi) if (x != null) set.Add(x);
        foreach (var x in FindObjectsOfType<Dusman>()) set.Add(x);
        foreach (var x in set)
        {
            if (x == dusman) continue;
            // insansı ceset kemiklerinden ölçülür: yatan cesedin çizici kutusu ayaktaki boyda kalıyor, kamera hayali kutuya girip sıçrıyordu
            var an = x.GetComponentInChildren<Animator>();
            if (an != null && an.isHuman)
            {
                Transform B(HumanBodyBones k) => an.GetBoneTransform(k);
                void Ekle(Transform a, Transform b) { if (a != null && b != null && a != b) { digerA.Add(a); digerB.Add(b); } }
                Ekle(B(HumanBodyBones.Hips), B(HumanBodyBones.Head)); Ekle(B(HumanBodyBones.Hips), B(HumanBodyBones.LeftFoot)); Ekle(B(HumanBodyBones.Hips), B(HumanBodyBones.RightFoot));
                Ekle(B(HumanBodyBones.LeftUpperArm), B(HumanBodyBones.LeftHand)); Ekle(B(HumanBodyBones.RightUpperArm), B(HumanBodyBones.RightHand));
                continue;
            }
            var rs = new List<Renderer>();
            foreach (var r in x.GetComponentsInChildren<Renderer>()) if (r is SkinnedMeshRenderer || r is MeshRenderer) rs.Add(r);
            if (rs.Count > 0) digerZombiler.Add(rs.ToArray());
        }
    }

    readonly List<Transform> digerA = new List<Transform>(), digerB = new List<Transform>();

    bool DigerZombide(Vector3 p, float r)
    {
        for (int i = 0; i < digerA.Count; i++)
            if (digerA[i] != null && digerB[i] != null && Vector3.Distance(p, EnYakinNokta(p, digerA[i].position, digerB[i].position)) < r + 0.18f) return true;
        foreach (var rs in digerZombiler)
        {
            bool ilk = true;
            Bounds b = default;
            foreach (var x in rs)
            {
                if (x == null || !x.enabled) continue;
                if (ilk) { b = x.bounds; ilk = false; } else b.Encapsulate(x.bounds);
            }
            if (!ilk && b.SqrDistance(p) < r * r) return true;
        }
        return false;
    }

    bool KameraBos(Vector3 p, float r, float govdePay)
    {
        int n = Physics.OverlapSphereNonAlloc(p, r, carpTampon, kameraMaskesi, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var c = carpTampon[i];
            if (c == null || c == yoklayici) continue;
            if (dusman != null && c.transform.IsChildOf(dusman.transform)) continue;
            return false;
        }
        if (KutuyaYakin(p, r) || DigerZombide(p, r)) return false;
        return GovdeUzak(p) >= govdePay;
    }

    // a'dan q'ya görüş: duvar, dekor, öbür zombi kesmesin; govdeEngel: vurulanın gövdesi de engel (girişi görmek için)
    bool GorusAcik(Vector3 a, Vector3 q, bool govdeEngel)
    {
        Vector3 d = q - a;
        float u = d.magnitude;
        if (u < 1e-3f) return true;
        Vector3 y = d / u;
        int n = Physics.RaycastNonAlloc(a, y, isinTampon, u, kameraMaskesi, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var c = isinTampon[i].collider;
            if (c == null || c == yoklayici) continue;
            if (dusman != null && c.transform.IsChildOf(dusman.transform)) continue;
            return false;
        }
        var isin = new Ray(a, y);
        foreach (var b in engelKutulari) if (b.IntersectRay(isin, out float t) && t < u - 0.02f) return false;
        if (govdeEngel && GovdeKeser(a, q - y * Mathf.Min(0.1f, u * 0.5f), -0.03f)) return false;
        return true;
    }

    void YoklayiciKur()
    {
        if (yoklayici != null) return;
        var go = new GameObject("SonMermiYoklayici") { layer = 2 };
        go.transform.position = new Vector3(0f, -5000f, 0f);
        yoklayici = go.AddComponent<SphereCollider>();
        yoklayici.isTrigger = true;
    }

    // kapalı yerdeki kamerayı dışarı iter: çarpıştırıcılardan, dekor kutularından, vurulanın gövdesinden
    Vector3 DisariIt(Vector3 p, float r, float govdePay)
    {
        YoklayiciKur();
        for (int k = 0; k < 4; k++)
        {
            Vector3 it = Vector3.zero;
            yoklayici.radius = r;
            int n = Physics.OverlapSphereNonAlloc(p, r, carpTampon, kameraMaskesi, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = carpTampon[i];
                if (c == null || c == yoklayici || (dusman != null && c.transform.IsChildOf(dusman.transform))) continue;
                if (Physics.ComputePenetration(yoklayici, p, Quaternion.identity, c, c.transform.position, c.transform.rotation, out Vector3 yonu, out float boy))
                    it += yonu * boy;
            }
            foreach (var b in engelKutulari) it += KutudanCikar(b, p, r);
            float g = GovdeUzak(p, out Vector3 eksen);
            if (g < govdePay)
            {
                Vector3 d = p - eksen;
                if (d.sqrMagnitude < 1e-8f) d = Vector3.up;
                it += d.normalized * (govdePay - g);
            }
            if (it.sqrMagnitude < 1e-8f) break;
            p += it * 1.05f;
        }
        return p;
    }

    // kamera yeri son denetim: temizse olduğu gibi; değilse dışarı itilir; o da olmazsa son temiz yer
    Vector3 GuvenliYer(Vector3 p, float r, float govdePay)
    {
        if (KameraBos(p, r, govdePay)) { sonGuvenli = p; guvenliVar = true; return p; }
        Vector3 q = DisariIt(p, r, govdePay);
        if (KameraBos(q, r * 0.8f, govdePay * 0.8f)) { sonGuvenli = q; guvenliVar = true; return q; }
        return guvenliVar ? sonGuvenli : q;
    }

    // ölüm yörüngesi: istenen yer kapalıysa (duvar, siper, düşen gövde) yörüngede en yakın açık yere yumuşakça kayar
    float yorungeEkYaw, yorungeEkYawHiz, yorungeEkUzak, yorungeEkUzakHiz, sonEkYaw, sonEkUzak;
    static readonly float[] YorungeSapma = { 0f, 20f, -20f, 40f, -40f, 65f, -65f, 90f, -90f, 120f, -120f, 150f, -150f, 180f };
    static readonly float[] YorungeUzama = { 0f, 0.4f, 0.8f };

    static Vector3 Yorunge(Vector3 merkez, float yaw, float uzak, float yuk) => merkez + new Vector3(Mathf.Sin(yaw) * uzak, yuk, Mathf.Cos(yaw) * uzak);

    Vector3 YorungeGuvenli(Vector3 bakis, float yaw, float uzak, float yuk, float dt)
    {
        float pay = 0.35f * boyOlcu;
        bool Uygun(float dy, float du)
        {
            Vector3 p = Yorunge(bakis, yaw + dy * Mathf.Deg2Rad, uzak + du * boyOlcu, yuk);
            return KameraBos(p, 0.18f, pay) && GorusAcik(p, bakis, false);
        }
        float hy = sonEkYaw, hu = sonEkUzak;
        // önce asıl yörünge, sonra az önce seçilen, sonra en küçük sapma
        if (Uygun(0f, 0f)) { hy = 0f; hu = 0f; }
        else if (!Uygun(sonEkYaw, sonEkUzak))
        {
            bool bulundu = false;
            foreach (float dy in YorungeSapma)
            {
                foreach (float du in YorungeUzama)
                    if (Uygun(dy, du)) { hy = dy; hu = du; bulundu = true; break; }
                if (bulundu) break;
            }
        }
        sonEkYaw = hy; sonEkUzak = hu;
        float h = Mathf.Max(dt, 1e-4f);
        // tam beden için yörünge ~3 m: açık yana kayış yayda en çok 3 m/sn (kare başı sıçrama olmasın)
        float azamiAci = 3f / Mathf.Max(0.5f, uzak) * Mathf.Rad2Deg;
        yorungeEkYaw = Mathf.SmoothDampAngle(yorungeEkYaw, hy, ref yorungeEkYawHiz, 0.35f, azamiAci, h);
        yorungeEkUzak = Mathf.SmoothDamp(yorungeEkUzak, hu, ref yorungeEkUzakHiz, 0.35f, 2f, h);
        Vector3 son = Yorunge(bakis, yaw + yorungeEkYaw * Mathf.Deg2Rad, uzak + yorungeEkUzak * boyOlcu, yuk);
        if (Physics.Raycast(son + Vector3.up * 2f, Vector3.down, out RaycastHit zemin, 4f, engelMaskesi, QueryTriggerInteraction.Ignore))
            son.y = Mathf.Max(son.y, zemin.point.y + 0.25f);
        return son;
    }

    void HalkaBirak(Vector3 p, float olcek)
    {
        if (ekKaynak == null) return;
        Halka h = null;
        foreach (var x in halkalar) if (t - x.dogus > 0.62f) { h = x; break; }
        if (h == null)
        {
            if (halkalar.Count >= 24) return;
            var tr = Bilboard("Halka", halkaDoku, new Color(0.75f, 0.88f, 1f, 0f));
            h = new Halka { t = tr, m = tr.GetComponent<MeshRenderer>().sharedMaterial };
            halkalar.Add(h);
        }
        h.dogus = t;
        h.boy = (tur == "sacma" ? 0.05f : 0.022f) * olcek;
        h.t.position = p;
        h.t.rotation = Quaternion.LookRotation(yon);
        h.t.gameObject.SetActive(true);
    }

    void HalkalariGuncelle()
    {
        foreach (var h in halkalar)
        {
            if (!h.t.gameObject.activeSelf) continue;
            float u = (t - h.dogus) / 0.6f;
            if (u >= 1f) { h.t.gameObject.SetActive(false); continue; }
            h.t.localScale = Vector3.one * Mathf.Lerp(h.boy, h.boy * 6f, Cikis(u));
            h.m.SetColor("_BaseColor", new Color(0.75f, 0.88f, 1f, 0.38f * (1f - u) * (1f - u)));
        }
    }

    // ---- isabet: mermi gövdeye girdi
    void IsabetiIsle()
    {
        isabetIslendi = true;
        evre = "isabet";
        carpmaKamPos = kam.transform.position;
        carpmaKamRot = kam.transform.rotation;
        carpmaFov = kam.fieldOfView;
        // mermi birkaç cm daha ilerleyip gövdede kaybolur (Olum'da gizlenir)
        sicaklik.gameObject.SetActive(false);
        anaIsik.enabled = false; dolguIsik.enabled = false; namluIsik.enabled = false;
        carpmaFlas.gameObject.SetActive(true);
        carpmaHalka.gameObject.SetActive(true);
        carpmaIsik.enabled = true;
        if (sesUcus != null) sesUcus.Stop();
        if (sesIsabet != null) sesIsabet.Play();
        HedefiIzle();
        carpmaFlas.position = hedef;
        carpmaHalka.position = hedef;
        carpmaHalka.rotation = Quaternion.LookRotation(yon);
        carpmaIsik.transform.position = hedef - yon * 0.25f;
        KorunmayiGeriVer();
        // zombi uçuşta biraz kıpırdadı: isabet mermiyle aynı çizgide, vurulan noktanın şimdiki yerine yeniden alınır (kan / yara oraya)
        for (int i = 0; i < isabetler.Count; i++)
        {
            var k = isabetler[i];
            Vector3 p = k.Simdi;
            Vector3 fark = p - k.kaynak;
            float boy = fark.magnitude;
            if (boy < 0.05f || dusman == null) continue;
            if (Physics.Raycast(k.kaynak, fark / boy, out RaycastHit h, boy + 1.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && h.collider.GetComponentInParent<Dusman>() == dusman)
            {
                k.hit = h;
                k.yon = fark / boy;
                isabetler[i] = k;
            }
        }
        // ertelenen isabetler şimdi işlenir: yara, kan, uzuv, ölüm; son zombi düşünce WinGame -> ZaferiBekle
        var silahlar = new List<SilahTemel>();
        foreach (var i in isabetler) if (i.silah != null && !silahlar.Contains(i.silah)) silahlar.Add(i.silah);
        foreach (var s in silahlar)
        {
            try { s.ErtelenenleriIsle(isabetler); }
            catch (Exception e) { Debug.LogWarning("Son mermi isabeti islenirken hata: " + e); }
        }
        // ateş anında öldürücüydü: kıpırdama yüzünden isabet kaydıysa yine de ölür (son mermi hep bitirir)
        if (dusman != null && !dusman.OlduMu && !dusman.zararGormezMi)
        {
            try { dusman.EnemyHeal(dusman.heal + 1f); }
            catch (Exception e) { Debug.LogWarning("Son mermi oldurme hatasi: " + e); }
        }
        BolgeTepkisi();
        // ölmediyse: ZAFER yok, kısa ağır çekim, sonra oyuna dönülür; öldüyse süre düşüşe göre
        // 25.11: dalga sonu GameManager.LateUpdate'te işleniyor, ZaferiBekle bu kareden sonra gelir: son zombi düştüyse zafer bekleniyor
        bool zaferGelecek = zafer || (dusman != null && dusman.OlduMu && gm != null && gm.ZaferBekliyor);
        olumSure = zaferGelecek ? 99f : 1.1f;
        gogus = GogusNoktasi();
        zeminY = Physics.Raycast(gogus + Vector3.up * 0.5f, Vector3.down, out RaycastHit z, 6f, engelMaskesi, QueryTriggerInteraction.Ignore)
            ? z.point.y : (dusman != null ? dusman.transform.position.y : gogus.y - 1.3f);
        Vector3 v0 = carpmaKamPos - gogus;
        yorungeYaw0 = Mathf.Atan2(v0.x, v0.z) * Mathf.Rad2Deg;
        yorungeMesafe0 = Mathf.Max(0.6f, new Vector2(v0.x, v0.z).magnitude);
        yorungeYuk0 = v0.y;
    }

    // vurulan yere göre ek tepki (oyunun kendi tepkisinin üstüne): kafa geriye savrulur, gövde itilir, kol savrulur, bacakta diz kırılır
    void BolgeTepkisi()
    {
        if (dusman == null || dusman.Tepki == null || isabetler.Count == 0) return;
        var tepki = dusman.Tepki;
        var ilk = isabetler[0];
        Vector3 nokta = ilk.Simdi;
        try
        {
            switch (bolge)
            {
                case Bolge.Kafa: tepki.Vur(yon, 12f, 0.05f, 30f, nokta); break;
                case Bolge.Govde: tepki.Vur(yon, 24f, 0.18f, 10f, nokta); break;
                case Bolge.Kol: tepki.Vur(yon, 10f, 0.05f, 6f, nokta); tepki.UzuvVur(ilk.kemik, yon, 70f, dusman); break;
                case Bolge.Bacak: tepki.Vur(-yon, 8f, 0f, 4f, nokta); tepki.UzuvVur(ilk.kemik, yon, 70f, dusman); break;
            }
        }
        catch (Exception e) { Debug.LogWarning("Son mermi bolge tepkisi: " + e); }
    }

    Vector3 GogusNoktasi()
    {
        if (gogusKemik != null) return gogusKemik.position;
        if (zombiRenderer != null)
        {
            bool ilk = true;
            Bounds b = default;
            foreach (var r in zombiRenderer)
            {
                if (r == null || !r.enabled) continue;
                if (ilk) { b = r.bounds; ilk = false; } else b.Encapsulate(r.bounds);
            }
            if (!ilk) return b.center + Vector3.up * b.extents.y * 0.25f;
        }
        return dusman != null ? dusman.transform.position + Vector3.up * 1.3f : hedef;
    }

    // ölüm: göğüs yere inince (ya da en geç TDusmeEnGec) ZAFER çarpar, TTut sonra kararır (öne düşüş dizlerde bekleyip geç iner)
    const float TDusmeEnGec = 4.2f, TTut = 1.6f, DusmeYuksekligi = 0.55f;
    float zeminY, dusmeU = -1f;
    Light cesetIsik;

    // kalça ile baş arası: yatan gövdenin ortası
    Vector3 GovdeOrtasi()
    {
        if (animator != null && animator.isHuman)
        {
            var k = animator.GetBoneTransform(HumanBodyBones.Hips);
            var b = animator.GetBoneTransform(HumanBodyBones.Head);
            if (k != null && b != null) return (k.position + b.position) * 0.5f;
        }
        return gogus;
    }

    // ölüm animasyonu çevreyle çarpışmıyor: kafa / göğüs / kalça / bacaklar bir engelin (siper, duvar, araba) içine girdiyse
    // gövde yatayda dışarı itilir; zemin ve eğimler (yukarı bakan yüzeyler) sayılmaz
    SphereCollider yoklayici;
    readonly Collider[] carpTampon = new Collider[32];
    static readonly HumanBodyBones[] ItilenKemikler =
        { HumanBodyBones.Head, HumanBodyBones.Chest, HumanBodyBones.Hips, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot };

    void CesediIt(float dt)
    {
        if (dusman == null || animator == null || !animator.isHuman || dt <= 0f) return;
        if (yoklayici == null)
        {
            var go = new GameObject("SonMermiYoklayici") { layer = 2 };
            go.transform.position = new Vector3(0f, -5000f, 0f);
            yoklayici = go.AddComponent<SphereCollider>();
            yoklayici.isTrigger = true;
        }
        float olcek = Mathf.Max(0.5f, dusman.transform.lossyScale.y);
        Vector3 en = Vector3.zero;
        foreach (var kb in ItilenKemikler)
        {
            Transform k = animator.GetBoneTransform(kb);
            if (k == null) continue;
            float r = (kb == HumanBodyBones.Head ? 0.12f : kb == HumanBodyBones.Chest || kb == HumanBodyBones.Hips ? 0.16f : 0.08f) * olcek;
            yoklayici.radius = r;
            int n = Physics.OverlapSphereNonAlloc(k.position, r, carpTampon, engelMaskesi, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = carpTampon[i];
                if (c == null || c == yoklayici || c.transform.IsChildOf(dusman.transform)) continue;
                if (c.attachedRigidbody != null && !c.attachedRigidbody.isKinematic) continue;
                if (!Physics.ComputePenetration(yoklayici, k.position, Quaternion.identity, c, c.transform.position, c.transform.rotation, out Vector3 yonu, out float boy)) continue;
                Vector3 it = yonu * boy;
                Vector3 yatay = new Vector3(it.x, 0f, it.z);
                if (yatay.magnitude < 0.6f * it.magnitude) continue;
                if (yatay.sqrMagnitude > en.sqrMagnitude) en = yatay;
            }
            // çarpıştırıcısız dekor parçaları
            foreach (var b in engelKutulari)
            {
                Vector3 it = KutudanCikar(b, k.position, r);
                if (it.sqrMagnitude > en.sqrMagnitude) en = it;
            }
        }
        if (en.sqrMagnitude < 1e-6f) return;
        dusman.transform.position += en * Mathf.Clamp01(dt * 12f) + en.normalized * Mathf.Min(en.magnitude, 0.004f);
        itildi += en.magnitude * Mathf.Clamp01(dt * 12f);
    }

    public static float CesetItmesi => etkin != null ? etkin.itildi : 0f;
    float itildi;

    // bedenin uç noktaları (baş tepesi, eller, ayaklar, kalça) sınırının merkezi ve onu saran küre
    static readonly HumanBodyBones[] BedenUclari =
        { HumanBodyBones.Hips, HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg };

    Vector3 bedenMerkez, bedenMerkezHiz, oncekiOlumKam;
    bool olumKamVar;
    float bedenR, bedenRHiz, bedenUzak = -1f, bedenUzakHiz;

    bool BedenKuresi(out Vector3 merkez, out float yaricap)
    {
        merkez = gogus; yaricap = 0f;
        if (animator == null || !animator.isHuman || kafaKemik == null) return false;
        var b = new Bounds(KafaMerkezi() + Vector3.up * (0.12f * iskeletOlcek), Vector3.zero);
        foreach (var k in BedenUclari)
        {
            var tr = animator.GetBoneTransform(k);
            if (tr != null) b.Encapsulate(tr.position);
        }
        merkez = b.center;
        yaricap = b.extents.magnitude + 0.1f * iskeletOlcek;
        return true;
    }

    // ---- ölüm: ağır çekim, zombinin etrafında dönen kamera
    void Olum(float dt)
    {
        float u = t - tCarpma;
        evre = u < olumSure ? "olum" : "karartma";
        // zaman: çarpmada neredeyse durur (kan havada asılı), sonra hızla açılır; çöküş gerçek hızda
        float ts = u < 0.25f ? 0.03f : u < 0.7f ? Mathf.Lerp(0.03f, 0.25f, Ara(u, 0.25f, 0.7f)) : Mathf.Lerp(0.25f, 1f, Ara(u, 0.7f, 1.3f));
        Time.timeScale = ts;
        if (zafer && dusmeU < 0f && u > 0.5f && (GogusNoktasi().y - zeminY < DusmeYuksekligi || u >= TDusmeEnGec))
        {
            dusmeU = u;
            olumSure = u + TTut;
        }
        bool dustu = dusmeU >= 0f;
        // mermi gövdeye girer, sonra görünmez
        if (u < 0.1f) MermiKoy(Yol(t), MermiOlcegi(mesafe));
        else if (mermiKok.gameObject.activeSelf || (mermiler.Count > 0 && mermiler[0].gameObject.activeSelf))
        {
            mermiKok.gameObject.SetActive(false);
            foreach (var m in mermiler) m.gameObject.SetActive(false);
        }

        // ceset bir sipere / duvara girmesin: kemikler engelin içindeyse gövde yatayda dışarı itilir
        CesediIt(dt);

        // göğüs düşerken yumuşak takip; yere inince bakış gövdenin ortasına (kalça-baş arası) kayar
        if (dusman != null) gogus = Vector3.Lerp(gogus, GogusNoktasi(), 1f - Mathf.Exp(-dt * 7f));
        float yer = dustu ? Ara(u, dusmeU - 0.1f, dusmeU + 0.9f) : 0f;
        Vector3 bakis = Vector3.Lerp(gogus, GovdeOrtasi(), yer);
        float e = Cikis(Mathf.Clamp01(u / TOlum));
        float yaw = (yorungeYaw0 + yorungeYon * 55f * e) * Mathf.Deg2Rad;
        // yere inince geri çekilip yükselir: bütün ceset ve üstünde ZAFER kadraja girer
        float uzak = Mathf.Lerp(Mathf.Lerp(yorungeMesafe0, Mathf.Max(yorungeMesafe0, 2.4f * boyOlcu), Yum(u / TOlum)), 2.9f * boyOlcu, yer);
        float yuk = Mathf.Lerp(Mathf.Lerp(yorungeYuk0, 0.45f * boyOlcu, Yum(u / TOlum)), 1.55f * boyOlcu, yer);
        float fovO = Mathf.Lerp(Mathf.Lerp(38f, 46f, Yum(u / TOlum)), 42f, yer);
        // 14.12 (kullanıcı: "ölüm animasyonunu tam göremiyorum"): çarpmanın donuk anından sonra kadraj bütün bedeni (baş, eller, ayaklar) alır;
        // bakış bedenin ortasına, uzaklık beden küresi dikey görüşe sığacak kadar
        // çarpma anı yakından kalır, sonra 1 sn'de yumuşakça geri çekilir (kare başı kayma 0.15 m altında)
        float cerceve = Ara(u, 0.25f, 1.25f);
        if (BedenKuresi(out Vector3 bm, out float br))
        {
            // düşerken savrulan uzuvlar sınırı karede zıplatıyor: merkez ve gereken uzaklık yumuşak izlenir
            float h = Mathf.Max(dt, 1e-4f);
            if (bedenUzak < 0f) { bedenMerkez = bm; bedenR = br; }
            bedenMerkez = Vector3.SmoothDamp(bedenMerkez, bm, ref bedenMerkezHiz, 0.25f, 2.5f, h);
            bedenR = Mathf.SmoothDamp(bedenR, br, ref bedenRHiz, 0.3f, 2f, h);
            bakis = Vector3.Lerp(bakis, bedenMerkez, cerceve);
            float gerek = bedenR / Mathf.Sin(fovO * 0.5f * Mathf.Deg2Rad) * 1.06f;
            float yatayGerek = Mathf.Sqrt(Mathf.Max(0f, gerek * gerek - yuk * yuk));
            float hedefUzak = Mathf.Lerp(uzak, yatayGerek, cerceve);
            bedenUzak = bedenUzak < 0f ? hedefUzak : Mathf.SmoothDamp(bedenUzak, hedefUzak, ref bedenUzakHiz, 0.35f, 2.5f, h);
            uzak = Mathf.Max(uzak, bedenUzak);
        }
        // 14.12: eski küre taraması zombileri saymıyordu, düşen gövde kameranın içinden geçiyordu: istenen yer kapalıysa yörüngede açık yere kayar
        Vector3 istenen = YorungeGuvenli(bakis, yaw, uzak, yuk, dt);
        var hedefPoz = Poz.Bak(istenen, bakis, fovO);
        var kp = Poz.Karis(new Poz { pos = carpmaKamPos, rot = carpmaKamRot, fov = carpmaFov }, hedefPoz, Ara(u, 0f, 0.6f));
        // cesede yukarıdan yumuşak ay ışığı (siyah üniforma karanlık asfaltta kayboluyordu)
        if (cesetIsik != null)
        {
            float g = Ara(u, 0.2f, 1.2f) * (0.45f + 0.55f * yer);
            cesetIsik.enabled = g > 0.01f;
            cesetIsik.intensity = 2.4f * g * boyOlcu;
            Vector3 kamYan = Vector3.ProjectOnPlane(kam.transform.position - bakis, Vector3.up).normalized;
            cesetIsik.transform.position = bakis + Vector3.up * (2.3f * boyOlcu) + kamYan * (0.9f * boyOlcu);
            cesetIsik.transform.rotation = Quaternion.LookRotation(bakis - cesetIsik.transform.position);
        }
        // çarpma sarsıntısı
        float sars = 0.03f * Mathf.Exp(-u / 0.18f);
        kp.pos += new Vector3(Mathf.PerlinNoise(u * 40f, 1.3f) - 0.5f, Mathf.PerlinNoise(2.1f, u * 40f) - 0.5f, Mathf.PerlinNoise(u * 37f, 5.7f) - 0.5f) * 2f * sars;
        // tanıktan yörüngeye geçerken de gövdeye / engele girmesin
        kp.pos = GuvenliYer(kp.pos, 0.15f, 0.3f * boyOlcu);
        // son güvence: zemin / engel düzeltmesi tek karede sıçratmasın; ara yer temizse en çok 3.6 m/sn, kapalıysa güvenlik önce
        if (olumKamVar)
        {
            Vector3 sinirli = Vector3.MoveTowards(oncekiOlumKam, kp.pos, 3.6f * Mathf.Max(dt, 1e-4f));
            if (KameraBos(sinirli, 0.15f, 0.3f * boyOlcu)) kp.pos = sinirli;
        }
        oncekiOlumKam = kp.pos; olumKamVar = true;
        KameraKoy(kp);

        // çarpma flaşı, halka, ışık
        float cf = Mathf.Exp(-u / 0.07f);
        carpmaFlas.rotation = Quaternion.LookRotation(carpmaFlas.position - kam.transform.position);
        carpmaFlas.localScale = Vector3.one * Mathf.Lerp(0.15f, 0.5f, 1f - cf);
        RenkAlfa(carpmaFlas, 0.7f * cf);
        float hu = Mathf.Clamp01(u / 0.4f);
        carpmaHalka.localScale = Vector3.one * Mathf.Lerp(0.05f, 1.1f, Cikis(hu));
        RenkAlfa(carpmaHalka, 0.5f * (1f - hu) * (1f - hu));
        // beyaz gömlekte görüntüyü patlatmasın
        carpmaIsik.intensity = 3f * Mathf.Exp(-u / 0.12f);
        foreach (var iz in izler) iz.widthMultiplier = Mathf.Max(0f, iz.widthMultiplier * (1f - dt * 6f));

        // post: çarpma darbesi, sonra odak zombide
        mercek.intensity.Override(0.28f * Mathf.Exp(-u / 0.2f));
        renkSapmasi.intensity.Override(0.2f + 0.7f * Mathf.Exp(-u / 0.16f));
        renk.saturation.Override(temelDoygunluk + Mathf.Lerp(-40f, -22f, Ara(u, 0f, 0.8f)));
        float yerIsik = dustu ? Ara(u, dusmeU - 0.2f, dusmeU + 0.8f) : 0f;
        renk.postExposure.Override(temelPoz + 0.3f + 0.35f * yerIsik);
        vinyet.intensity.Override(Vinyet(0.12f * Mathf.Exp(-u / 0.3f) - 0.08f * yerIsik));
        alan.focusDistance.Override(Mathf.Max(0.3f, Vector3.Distance(kam.transform.position, bakis)));
        alan.aperture.Override(3.5f);
        alan.focalLength.Override(55f);

        // arayüz
        flas.color = new Color(1f, 0.93f, 0.86f, 0.15f * Mathf.Exp(-u / 0.07f));
        float yazi = 1f - Ara(u, 0f, 0.35f);
        etiket.color = new Color(1f, 0.69f, 0.12f, yazi);
        silahYazi.color = new Color(0.62f, 0.68f, 0.76f, 0.85f * yazi);
        mesafeYazi.color = new Color(0.92f, 0.96f, 1f, yazi);
        mesafeYazi.text = Dil.F("{0:0.0} M", 0f);
        if (zafer && dustu)
        {
            // gövde yere çarptığı an
            if (!baslikOynadi && u >= dusmeU + 0.1f)
            {
                baslikOynadi = true;
                baslik.Oynat(Dil.T("ZAFER"));
                if (sesSting != null && !stingCaldi) { sesSting.Play(); stingCaldi = true; }
                bilgi.text = BilgiSatiri();
            }
            sonEtiket.color = new Color(1f, 0.69f, 0.12f, Ara(u, dusmeU + 0.05f, dusmeU + 0.45f));
            bilgi.color = new Color(0.9f, 0.94f, 1f, 0.9f * Ara(u, dusmeU + 0.5f, dusmeU + 0.9f));
        }

        // ses: dünya yavaşça açılır
        if (suzgec != null) suzgec.cutoffFrequency = Mathf.Lerp(1800f, 6000f, Ara(u, 0f, 3f));

        // karartma -> panel
        if (u >= olumSure)
        {
            float k = Mathf.Clamp01((u - olumSure) / TKarartma);
            perde.color = new Color(0f, 0f, 0f, k);
            if (k >= 1f) Bitir();
        }
    }

    string BilgiSatiri()
    {
        var parca = new List<string>();
        bool kafa = false;
        foreach (var i in isabetler) kafa |= i.kafa;
        if (tur == "sacma") parca.Add(Dil.F("{0} SAÇMA", isabetler.Count));
        // vurulan yer (kafa kararı oyunun hasar kararıyla aynı)
        if (kafa) parca.Add(Dil.T(arkadan ? "ENSESİNDEN" : "KAFADAN"));
        else if (bolge == Bolge.Kafa) parca.Add(Dil.T("BOYNUNDAN"));
        else if (bolge == Bolge.Kol) parca.Add(Dil.T("KOLDAN"));
        else if (bolge == Bolge.Bacak) parca.Add(Dil.T("BACAKTAN"));
        else parca.Add(Dil.T(arkadan ? "SIRTINDAN" : "GÖVDEDEN"));
        parca.Add(Mathf.RoundToInt(isabetler[0].hit.distance) + " M");
        parca.Add(Dil.T(SilahAdi(silah)));
        return string.Join("  ·  ", parca);
    }

    // ---------------- bitiş ----------------
    void Bitir()
    {
        if (bitti) return;
        bitti = true;
        evre = "bitis";
        perde.color = new Color(0f, 0f, 0f, 1f);
        // perde açılırken panelin kendi ZAFER başlığıyla üst üste binmesin: yazılar siyahın arkasında kapanır
        foreach (Component y in new Component[] { baslik, bilgi, sonEtiket, etiket, silahYazi, mesafeYazi })
            if (y != null) y.gameObject.SetActive(false);
        GeriVer();
        Time.timeScale = 1f;
        etkin = null;
        var f = zaferBitince;
        zaferBitince = null;
        if (f != null)
        {
            try { f(); }
            catch (Exception e) { Debug.LogWarning("Zafer paneli acilirken hata: " + e); }
        }
        acilisBas = t;
    }

    float acilisBas;

    // panel açıldı (zaman durdu): siyah perde erir, bantlar çekilir, katman silinir
    void Acil(float dt)
    {
        float u = Mathf.Clamp01((t - acilisBas) / TAcilis);
        perde.color = new Color(0f, 0f, 0f, 1f - u);
        ustBant.anchoredPosition = new Vector2(0f, BantBoyu * u);
        altBant.anchoredPosition = new Vector2(0f, -BantBoyu * u);
        if (u >= 1f) Destroy(gameObject);
    }

    // oyuncu kamerası, arayüz, ses, silahlar eski haline; kendi nesnelerimiz silinir (perde tuvali erime için kalır)
    void GeriVer()
    {
        if (geriVerildi) return;
        geriVerildi = true;
        if (anaKam != null)
        {
            anaKam.cullingMask = anaMaske;
            if (anaVeri != null) anaVeri.renderPostProcessing = anaPost;
        }
        if (kam != null) Destroy(kam.gameObject);
        if (hacim != null) Destroy(hacim.gameObject);
        if (profil != null) Destroy(profil);
        foreach (var g in tuvaller)
        {
            if (g.grup == null) continue;
            if (g.eklendi) Destroy(g.grup);
            else g.grup.alpha = g.alfa;
        }
        tuvaller.Clear();
        foreach (var r in gizliRenderer) if (r != null) r.enabled = true;
        gizliRenderer.Clear();
        if (suzgec != null)
        {
            if (suzgecEklendi) Destroy(suzgec);
            else suzgec.cutoffFrequency = suzgecKesim0;
        }
        foreach (var o in new Object[] { mermiKok != null ? mermiKok.gameObject : null, sicaklik != null ? sicaklik.gameObject : null,
                                          namluYildiz != null ? namluYildiz.gameObject : null, carpmaFlas != null ? carpmaFlas.gameObject : null,
                                          carpmaHalka != null ? carpmaHalka.gameObject : null, anaIsik != null ? anaIsik.gameObject : null,
                                          dolguIsik != null ? dolguIsik.gameObject : null, namluIsik != null ? namluIsik.gameObject : null,
                                          carpmaIsik != null ? carpmaIsik.gameObject : null, cesetIsik != null ? cesetIsik.gameObject : null,
                                          yoklayici != null ? yoklayici.gameObject : null })
            if (o != null) Destroy(o);
        // isabet işlenmeden kapandıysa zombi dokunulmaz kalmasın
        KorunmayiGeriVer();
        foreach (var m in mermiler) if (m != null) Destroy(m.gameObject);
        foreach (var iz in izler) if (iz != null) Destroy(iz.gameObject);
        foreach (var h in halkalar) if (h.t != null) Destroy(h.t.gameObject);
        halkalar.Clear();
        foreach (var m in malzemeler) if (m != null) Destroy(m);
        malzemeler.Clear();
        foreach (var a in agler) if (a != null) Destroy(a);
        agler.Clear();
        if (sesUcus != null) sesUcus.Stop();
    }

    void OnDestroy()
    {
        if (!bitti)
        {
            // yarıda silindi (sahne değişti vb.): oyun kilitli kalmasın
            GeriVer();
            Time.timeScale = 1f;
        }
        if (etkin == this) etkin = null;
        if (tuval != null) Destroy(tuval.gameObject);
    }

    // ---------------- yardımcılar ----------------
    void SilahlariGizle()
    {
        silahlarGizli = true;
        var liste = new HashSet<Renderer>();
        if (anaKam != null) liste.UnionWith(anaKam.GetComponentsInChildren<Renderer>(true));
        var oyuncu = FindObjectOfType<StarterAssets.FirstPersonController>();
        if (oyuncu != null) liste.UnionWith(oyuncu.GetComponentsInChildren<Renderer>(true));
        if (gm.Weapons != null) foreach (GameObject w in gm.Weapons) if (w != null) liste.UnionWith(w.GetComponentsInChildren<Renderer>(true));
        foreach (var r in liste)
        {
            if (r == null || !r.enabled) continue;
            r.enabled = false;
            gizliRenderer.Add(r);
        }
    }

    void KameraKoy(Poz p)
    {
        kam.transform.SetPositionAndRotation(p.pos, p.rot);
        kam.fieldOfView = p.fov;
    }

    static void RenkAlfa(Transform tr, float a)
    {
        var mr = tr.GetComponent<MeshRenderer>();
        if (mr == null || mr.sharedMaterial == null) return;
        Color c = mr.sharedMaterial.GetColor("_BaseColor");
        c.a = a;
        mr.sharedMaterial.SetColor("_BaseColor", c);
        mr.enabled = a > 0.003f;
    }

    struct Poz
    {
        public Vector3 pos;
        public Quaternion rot;
        public float fov;

        public static Poz Bak(Vector3 pos, Vector3 hedef, float fov, float yatma = 0f)
        {
            Vector3 d = hedef - pos;
            if (d.sqrMagnitude < 1e-8f) d = Vector3.forward;
            return new Poz { pos = pos, rot = Quaternion.LookRotation(d.normalized, Vector3.up) * Quaternion.Euler(0f, 0f, yatma), fov = fov };
        }

        public static Poz Karis(Poz a, Poz b, float u) =>
            new Poz { pos = Vector3.Lerp(a.pos, b.pos, u), rot = Quaternion.Slerp(a.rot, b.rot, u), fov = Mathf.Lerp(a.fov, b.fov, u) };
    }

    static Image Resim(Transform ust, string ad, Color c)
    {
        var g = new GameObject(ad, typeof(RectTransform));
        g.transform.SetParent(ust, false);
        var im = g.AddComponent<Image>();
        im.color = c;
        im.raycastTarget = false;
        return im;
    }

    static void Ger(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }

    static RectTransform Bant(RectTransform ust, string ad, bool ustte)
    {
        var g = new GameObject(ad, typeof(RectTransform));
        var rt = (RectTransform)g.transform;
        rt.SetParent(ust, false);
        rt.anchorMin = new Vector2(0f, ustte ? 1f : 0f);
        rt.anchorMax = new Vector2(1f, ustte ? 1f : 0f);
        rt.pivot = new Vector2(0.5f, ustte ? 1f : 0f);
        rt.sizeDelta = new Vector2(0f, BantBoyu);
        rt.anchoredPosition = new Vector2(0f, ustte ? BantBoyu : -BantBoyu);
        var im = g.AddComponent<Image>();
        im.color = Color.black;
        im.raycastTarget = false;
        return rt;
    }

    static TextMeshProUGUI Yazi(Transform ust, string ad, string metin, TMP_FontAsset font, float boy, Color c, Vector2 konum, Vector2 alanBoyu, TextAlignmentOptions hiza)
    {
        var g = new GameObject(ad, typeof(RectTransform));
        var rt = (RectTransform)g.transform;
        rt.SetParent(ust, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, ust is RectTransform r && r.name.EndsWith("Bant") ? (r.name == "UstBant" ? 1f : 0f) : 0.5f);
        rt.anchoredPosition = konum;
        rt.sizeDelta = alanBoyu;
        var y = g.AddComponent<TextMeshProUGUI>();
        if (font != null) y.font = font;
        y.text = metin;
        y.fontSize = boy;
        y.color = c;
        y.alignment = hiza;
        y.enableWordWrapping = false;
        y.overflowMode = TextOverflowModes.Overflow;
        y.raycastTarget = false;
        return y;
    }
}
