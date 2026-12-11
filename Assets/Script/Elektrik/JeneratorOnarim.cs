using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// jeneratörün yanında E basılı: silah iner, iki kol görünür, sağ el anahtarla paneli sıkar (3 sn), kıvılcım + çekiç sesleri, bitince
// savunma çubuğuna pay eklenir (Zorluk.onarimMiktari), şebeke geri gelir; aynı jeneratör bir süre soğur. yürüme / ateş kilitli,
// bakış serbest (çok dönülürse iptal). kollar Resources/TamirKollari (Oyun > Tamir > Kollari kur), poz tablosu burada
[DefaultExecutionOrder(105)]
public class JeneratorOnarim : MonoBehaviour
{
    public static JeneratorOnarim Instance { get; private set; }
    public static bool Mesgul => Instance != null && Instance.durum != Durum.Bos;
    public static bool HareketKilidi => Mesgul;

    [Tooltip("Govde yuzeyine bu kadar (m) yakinken ve ona bakarken onarilabilir.")]
    public float menzil = 3.0f;
    [Tooltip("Bakis ile jenerator arasindaki aci bundan buyukse istem cikmaz / onarim iptal.")]
    public float bakisAcisi = 50f, iptalAcisi = 80f;
    public float silahInisSuresi = 0.18f, silahKalkisSuresi = 0.3f;

    enum Durum { Bos, Onariyor, Bitiyor }
    Durum durum = Durum.Bos;
    GameManager gm;
    Transform kamera, silahKoku;
    BombaKollari kollar;
    SavunmaNoktasi hedef, aday;
    Vector3 panelNoktasi;
    float t, sure, silahInis, basiliSure, sonrakiKivilcim, sonrakiSes, bitisZamani;
    bool tamamlandi;
    // bu oturumda onarılan (az az dolar) ve oturumun tavanı (Zorluk.onarimMiktari); sadece hedefin kendi hasarı kadar
    float oturumOnarilan, oturumSinir;
    readonly Dictionary<SavunmaNoktasi, float> sogumalar = new Dictionary<SavunmaNoktasi, float>();
    static AudioClip[] anahtarSesleri;
    static AudioClip tamamSesi;
    static bool seslerArandi;

    // istem: alt ortada "E · JENERATÖRÜ ONAR", basılıyken akan çizgi; soğurken / sağlamken gri
    RectTransform istem, cizgi, dolgu;
    CanvasGroup istemGrup;
    TextMeshProUGUI istemYazi;
    Image dolguResim;
    float istemAlfa, istemGenislik = 480f;
    int istemTur = -1;
    const float IstemEnFazla = 1100f;

    // kollar (kamera uzayı, metre): sol avuç panele dayanır, sağ el anahtarı panelin üstünde sıkar; döngü 0.35-1.15 (0.8 sn), çıkış 1.15-1.5
    // sagBilek.x: önkol ekseni etrafında büküm (anahtarı çevirme)
    static readonly BombaKollari.Poz[] Pozlar =
    {
        new BombaKollari.Poz { t = 0f,    sag = new Vector3(0.22f, -0.42f, 0.36f), sagDirsek = new Vector3(1f, -1f, -0.2f), sol = new Vector3(-0.08f, -0.40f, 0.34f), solDirsek = new Vector3(-1f, -1f, 0f) },
        new BombaKollari.Poz { t = 0.18f, sag = new Vector3(0.20f, -0.22f, 0.46f), sagDirsek = new Vector3(1f, -0.9f, -0.3f), sol = new Vector3(-0.17f, -0.18f, 0.46f), solDirsek = new Vector3(-1f, -0.8f, -0.1f), solBilek = new Vector3(0f, 0f, -25f) },
        // 0.35: ellere varış - sol avuç panelde, sağ el anahtarla somunun üstünde
        new BombaKollari.Poz { t = 0.35f, dur = true, sag = new Vector3(0.16f, -0.12f, 0.55f), sagDirsek = new Vector3(1f, -0.8f, -0.4f), sagBilek = new Vector3(-30f, 0f, 0f), sol = new Vector3(-0.21f, -0.09f, 0.56f), solDirsek = new Vector3(-1f, -0.7f, -0.2f), solBilek = new Vector3(0f, 0f, -35f), govde = new Vector3(0f, 0f, 0.015f), govdeAci = new Vector3(2f, 0f, 0f) },
        // sıkma: bilek 65 derece döner, el aşağı-sağa iner (gövde hafif yüklenir)
        new BombaKollari.Poz { t = 0.62f, dur = true, sag = new Vector3(0.21f, -0.19f, 0.54f), sagDirsek = new Vector3(1f, -1f, -0.3f), sagBilek = new Vector3(38f, 0f, 0f), sol = new Vector3(-0.21f, -0.10f, 0.56f), solDirsek = new Vector3(-1f, -0.7f, -0.2f), solBilek = new Vector3(0f, 0f, -35f), govde = new Vector3(0.004f, -0.006f, 0.022f), govdeAci = new Vector3(3.5f, 1.5f, -1f) },
        // gevşet: anahtar geri alınır (hızlı), bir an bekler
        new BombaKollari.Poz { t = 0.84f, sag = new Vector3(0.17f, -0.14f, 0.53f), sagDirsek = new Vector3(1f, -0.85f, -0.4f), sagBilek = new Vector3(-20f, 0f, 0f), sol = new Vector3(-0.21f, -0.09f, 0.56f), solDirsek = new Vector3(-1f, -0.7f, -0.2f), solBilek = new Vector3(0f, 0f, -35f), govde = new Vector3(0f, 0f, 0.015f), govdeAci = new Vector3(2f, 0f, 0f) },
        new BombaKollari.Poz { t = 1.15f, dur = true, sag = new Vector3(0.16f, -0.12f, 0.55f), sagDirsek = new Vector3(1f, -0.8f, -0.4f), sagBilek = new Vector3(-30f, 0f, 0f), sol = new Vector3(-0.21f, -0.09f, 0.56f), solDirsek = new Vector3(-1f, -0.7f, -0.2f), solBilek = new Vector3(0f, 0f, -35f), govde = new Vector3(0f, 0f, 0.015f), govdeAci = new Vector3(2f, 0f, 0f) },
        // çıkış: eller geri çekilir
        new BombaKollari.Poz { t = 1.32f, sag = new Vector3(0.20f, -0.24f, 0.45f), sagDirsek = new Vector3(1f, -0.9f, -0.3f), sol = new Vector3(-0.16f, -0.22f, 0.44f), solDirsek = new Vector3(-1f, -0.8f, -0.1f), solBilek = new Vector3(0f, 0f, -20f) },
        new BombaKollari.Poz { t = 1.5f,  sag = new Vector3(0.22f, -0.44f, 0.36f), sagDirsek = new Vector3(1f, -1f, -0.2f), sol = new Vector3(-0.08f, -0.42f, 0.34f), solDirsek = new Vector3(-1f, -1f, 0f) },
    };
    const float DonguBas = 0.35f, DonguSon = 1.15f, Cikis = 1.5f;
    // tablodaki çalışma noktası (sağ elin döngüdeki ortası, kamera uzayı) ve kolun uzanabildiği en uzak (m)
    static readonly Vector3 CalismaMerkezi = new Vector3(0.16f, -0.12f, 0.55f);
    const float KolUzanimi = 0.62f;
    BombaKollari.Poz[] kaydirilmis;
    // döngüde sıkma anı (sesler / kıvılcım) ve her sıkmada kamera sarsıntısı
    const float SikmaAni = 0.62f;
    float kolZamani, dongu;
    int sikmaSayisi;

    void Awake() { Instance = this; }
    void OnDestroy() { if (Instance == this) Instance = null; }

    void Start()
    {
        gm = GetComponent<GameManager>() != null ? GetComponent<GameManager>() : GameManager.Instance;
        if (gm == null || gm.benimCam == null) { enabled = false; return; }
        kamera = gm.benimCam.transform;
        KollariKur();
        IstemKur();
    }

    void KollariKur()
    {
        var prefab = Resources.Load<GameObject>("TamirKollari");
        if (prefab == null)
        {
            Debug.LogWarning("JeneratorOnarim: Resources/TamirKollari yok (Oyun > Tamir > Kollari kur): onarim kolsuz oynar.");
            return;
        }
        Transform ornek = null;
        foreach (GameObject w in gm.Weapons)
            if (w != null && w.GetComponent<Pompalı>() != null) { ornek = w.transform; break; }
        if (ornek == null) foreach (GameObject w in gm.Weapons) if (w != null) { ornek = w.transform; break; }
        if (ornek == null) return;
        var go = Instantiate(prefab, kamera, false);
        go.name = "TamirKollari";
        go.transform.localPosition = ornek.localPosition;
        go.transform.localRotation = ornek.localRotation;
        go.transform.localScale = ornek.localScale;
        kollar = go.GetComponent<BombaKollari>();
        if (kollar != null)
        {
            kollar.pozlar = Pozlar;
            kollar.pimAni = 999f;
            kollar.pim = null;
            kollar.Hazirla();
        }
        go.SetActive(false);
    }

    Transform SilahKoku()
    {
        if (silahKoku == null && BombaAtici.Instance != null) silahKoku = BombaAtici.Instance.SilahKoku;
        return silahKoku;
    }

    // ---------------------------------------------------------------- aday
    SavunmaNoktasi AdayBul(out Vector3 nokta)
    {
        nokta = Vector3.zero;
        SavunmaNoktasi en = null;
        float enUzak = float.MaxValue;
        Vector3 goz = kamera.position;
        Vector3 ileri = kamera.forward;
        foreach (var sn in SavunmaNoktasi.Hepsi)
        {
            if (sn == null || !sn.isActiveAndEnabled) continue;
            Vector3 y = sn.YuzeyNoktasi(goz);
            Vector3 fark = y - goz;
            float yatay = new Vector2(fark.x, fark.z).magnitude;
            if (yatay > menzil) continue;
            Vector3 merkez = sn.GovdeSiniri.center;
            Vector3 bakis = merkez - goz;
            if (Vector3.Angle(ileri, bakis) > bakisAcisi) continue;
            if (yatay < enUzak) { enUzak = yatay; en = sn; nokta = y; }
        }
        return en;
    }

    float Soguma(SavunmaNoktasi sn) => sn != null && sogumalar.TryGetValue(sn, out float b) ? Mathf.Max(0f, b - Time.time) : 0f;

    void Update()
    {
        if (gm == null || kamera == null) return;
        bool durdu = GameManager.isGamePaused || GirisSahnesi.Oynuyor || BossGirisi.Oynuyor;
        float dt = Time.deltaTime;

        if (durum == Durum.Bos)
        {
            aday = durdu ? null : AdayBul(out panelNoktasi);
            // sadece hasar almış jeneratör onarılır; her onarım bir onarım kiti harcar
            bool sagl = aday != null && aday.Hasar <= 0.005f;
            float soguma = Soguma(aday);
            bool kitVar = gm.OnarimKiti > 0;
            bool olur = aday != null && !sagl && soguma <= 0f && kitVar && !BombaAtici.Mesgul && !SilahDegistirme.Suruyor;
            IstemGuncelle(aday != null && !durdu, olur, sagl, soguma, kitVar);
            if (olur && Input.GetKey(Tuslar.Etkilesim)) basiliSure += dt; else basiliSure = 0f;
            if (basiliSure >= 0.12f) Baslat(aday);
            // kit yokken E: hata sesi
            else if (aday != null && !sagl && !kitVar && Input.GetKeyDown(Tuslar.Etkilesim) && AudioManager.Ana != null) AudioManager.Ana.ErrorSound();
            return;
        }

        if (durdu)
        {
            // duraklatma panelinin üstünde istem kalmasın
            IstemGuncelle(false, false, false, 0f, true);
            return;
        }
        t += dt;
        if (durum == Durum.Onariyor)
        {
            silahInis = Mathf.MoveTowards(silahInis, 1f, dt / Mathf.Max(0.01f, silahInisSuresi));
            // E bırakıldı, çok dönüldü ya da jeneratör yok: iptal
            bool bakiyor = hedef != null && Vector3.Angle(kamera.forward, hedef.GovdeSiniri.center - kamera.position) <= iptalAcisi;
            bool basili = Input.GetKey(Tuslar.Etkilesim) || testBasili;
            if (!basili || !bakiyor || hedef == null || gm.AttackHeal <= 0f)
            {
                Bitir(false);
                return;
            }
            KolIlerle(dt);
            // az az dolar: oturum tavanına ya da hedefin hasarı bitene kadar
            float hiz = Zorluk.Simdiki.onarimMiktari / Mathf.Max(0.5f, Zorluk.Simdiki.onarimSuresi);
            float pay = Mathf.Min(hiz * dt, oturumSinir - oturumOnarilan);
            if (pay > 0f) oturumOnarilan += gm.JeneratorOnar(hedef, pay);
            if (hedef.Hasar <= 0.0005f || oturumOnarilan >= oturumSinir - 1e-4f || t >= sure * 1.5f) { Bitir(true); return; }
            IstemGuncelle(true, true, false, 0f, true);
        }
        else
        {
            // çıkış: kollar çekilir, silah kalkar
            KolIlerle(dt);
            silahInis = Mathf.MoveTowards(silahInis, 0f, dt / Mathf.Max(0.01f, silahKalkisSuresi));
            if (silahInis <= 0f && kolZamani >= Cikis) Durdur();
            IstemGuncelle(false, false, false, 0f, true);
        }
    }

    // kol zamanı: giriş (0-0.35), onarım boyunca döngü, bitince çıkış
    void KolIlerle(float dt)
    {
        float hiz = 1f;
        if (durum == Durum.Onariyor)
        {
            if (kolZamani < DonguBas) kolZamani = Mathf.Min(DonguBas, kolZamani + dt * hiz);
            else
            {
                float onceki = dongu;
                dongu += dt * hiz;
                float boy = DonguSon - DonguBas;
                if (Mathf.Repeat(onceki, boy) < SikmaAni - DonguBas && Mathf.Repeat(dongu, boy) >= SikmaAni - DonguBas) Sikma();
                if (onceki < boy && dongu >= boy) { /* ilk döngü tamam */ }
                kolZamani = DonguBas + Mathf.Repeat(dongu, boy);
            }
        }
        else
        {
            // bulunduğu döngü noktasından çıkışa: döngü sonuna kadar hızlı, sonra çıkış
            if (kolZamani < DonguSon) kolZamani = Mathf.Min(Cikis, kolZamani + dt * 3f);
            else kolZamani = Mathf.Min(Cikis, kolZamani + dt * 1.2f);
        }
    }

    // eller jeneratörün yüzeyine uzanır: tablo göz hizasındaki trafoya göre; alçak jeneratörde (Karantina) eller aşağı iner, uzaksa kol
    // uzanabildiği kadar o yöne gider (bakış dönünce de eller jeneratörün üstünde kalır). dinlenme pozları (ilk / son) kaymaz
    void EllerHedefe()
    {
        if (hedef == null) return;
        Vector3 yuzey = hedef.YuzeyNoktasi(kamera.position);
        Vector3 k = kamera.InverseTransformPoint(yuzey);
        k.z = Mathf.Max(0.25f, k.z);
        float uzak = k.magnitude;
        Vector3 merkez = k / Mathf.Max(0.001f, uzak) * Mathf.Min(KolUzanimi, Mathf.Max(0.3f, uzak - 0.1f));
        merkez.y = Mathf.Clamp(merkez.y, -0.4f, 0.1f);
        Vector3 kayma = merkez - CalismaMerkezi;
        kayma.x = 0f;
        if (kaydirilmis == null || kaydirilmis.Length != Pozlar.Length) kaydirilmis = new BombaKollari.Poz[Pozlar.Length];
        for (int i = 0; i < Pozlar.Length; i++)
        {
            BombaKollari.Poz p = Pozlar[i];
            float w = i == 0 || i == Pozlar.Length - 1 ? 0f : Mathf.Clamp01((p.t - 0.05f) / 0.3f) * Mathf.Clamp01((Cikis - p.t) / 0.3f);
            p.sag += kayma * w;
            p.sol += kayma * w;
            kaydirilmis[i] = p;
        }
        kollar.pozlar = kaydirilmis;
    }

    void Sikma()
    {
        sikmaSayisi++;
        SesleriBul();
        if (anahtarSesleri != null && anahtarSesleri.Length > 0)
        {
            var s = SesCalar.Cal2B(anahtarSesleri[sikmaSayisi % anahtarSesleri.Length], 0.75f);
            if (s != null) s.pitch = Random.Range(0.94f, 1.06f);
        }
        if (hedef != null) hedef.OnarimKivilcimi(panelNoktasi + Vector3.up * 0.15f + Random.insideUnitSphere * 0.12f, 0.6f + 0.4f * Random.value);
        if (KameraTepmesi.Instance != null) KameraTepmesi.Instance.Titret(0.35f, 0.5f);
    }

    void Baslat(SavunmaNoktasi sn)
    {
        hedef = sn;
        durum = Durum.Onariyor;
        t = 0f;
        kolZamani = 0f;
        dongu = 0f;
        sikmaSayisi = 0;
        tamamlandi = false;
        basiliSure = 0f;
        sure = Mathf.Max(1f, Zorluk.Simdiki.onarimSuresi);
        oturumOnarilan = 0f;
        oturumSinir = Mathf.Max(0.01f, Zorluk.Simdiki.onarimMiktari);
        // kit baştan harcanır; neredeyse hiç onarmadan bırakılırsa geri verilir (Bitir)
        kitHarcandi = gm.OnarimKitiKullan();
        if (kollar != null) { kollar.gameObject.SetActive(true); kollar.BombaElde(true); }
        SilahDegistirme.SesIndir();
        GeriBildirimHUD.IpucuGoster("Onarim", Tuslar.Ad(Tuslar.Eylem.Etkilesim), Dil.T("basılı tut  ·  bırakırsan onarım yarıda kalır"), 2, 3.5f);
    }

    void Bitir(bool tamam)
    {
        if (durum != Durum.Onariyor) return;
        tamamlandi = tamam;
        durum = Durum.Bitiyor;
        // silah geri kalkarken kurma sesi (23.11)
        SilahDegistirme.SesKaldir(SilahTemel.Eldeki);
        int yuzde = KazancYuzde(oturumOnarilan);
        // soğuma (varsa) onarılan payla orantılı (yarıda bırakınca tam bekleme yok)
        if (hedef != null && oturumOnarilan > 0.004f && Zorluk.Simdiki.onarimBeklemesi > 0f)
            sogumalar[hedef] = Time.time + Mathf.Max(4f, Zorluk.Simdiki.onarimBeklemesi * Mathf.Clamp01(oturumOnarilan / oturumSinir));
        // %2'den az onarıp bırakıldıysa kit boşa gitmesin; neredeyse sağlam jeneratörde biten ufak onarım da kit yemesin
        bool iade = kitHarcandi && oturumOnarilan < 0.02f;
        if (iade) gm.OnarimKitiIade();
        kitHarcandi = false;
        if (tamam && hedef != null)
        {
            bool saglam = hedef.Hasar <= 0.0005f;
            hedef.Onarildi();
            SesleriBul();
            if (tamamSesi != null) SesCalar.Cal(tamamSesi, hedef.GovdeSiniri.center, 0.9f, 0.98f, 1.02f, 2f, 40f);
            if (KameraTepmesi.Instance != null) KameraTepmesi.Instance.Titret(0.8f, 0.6f);
            GeriBildirimHUD.Bildir(Dil.T(hedef.ad), Dil.T(saglam ? "SAĞLAM" : "ONARILDI") + "  <color=#7FD99A>" + Dil.F("+%{0}", yuzde) + "</color>" +
                                   (saglam ? "" : "  ·  " + CanMetni(hedef, false)) + (iade ? "  ·  " + Dil.T("kit geri verildi") : ""), 3f);
        }
        else if (!tamam) GeriBildirimHUD.Bildir(Dil.T("ONARIM"), Dil.T("YARIDA KALDI") + (iade ? "  ·  " + Dil.T("kit geri verildi") : yuzde > 0 ? "  ·  " + Dil.F("<color=#7FD99A>+%{0}</color> kaldı  ·  kit harcandı", yuzde) : ""), 2.2f);
    }

    bool kitHarcandi;

    void Durdur()
    {
        durum = Durum.Bos;
        silahInis = 0f;
        Transform kok = SilahKoku();
        if (kok != null && !BombaAtici.Mesgul && !SilahDegistirme.Suruyor)
        {
            kok.localPosition = Vector3.zero;
            kok.localRotation = Quaternion.identity;
        }
        if (kollar != null) kollar.gameObject.SetActive(false);
        hedef = null;
        testBasili = false;
    }

    void LateUpdate()
    {
        if (durum == Durum.Bos || kamera == null) return;
        Transform kok = SilahKoku();
        if (kok != null)
        {
            float e = silahInis * silahInis * (3f - 2f * silahInis);
            kok.localRotation = Quaternion.Euler(42f * e, 0f, -8f * e);
            kok.localPosition = new Vector3(0f, -0.07f * e, 0f);
        }
        if (kollar != null)
        {
            bool gorunur = kolZamani < Cikis;
            if (kollar.gameObject.activeSelf != gorunur) kollar.gameObject.SetActive(gorunur);
            if (gorunur)
            {
                EllerHedefe();
                kollar.Uygula(kolZamani);
                // sıkarken kollar yüklenir gibi hafif titrer
                if (durum == Durum.Onariyor && kolZamani > DonguBas)
                    kollar.transform.localPosition += new Vector3(Mathf.Sin(Time.time * 31f) * 0.0012f, Mathf.Sin(Time.time * 27f) * 0.0015f, 0f);
            }
        }
    }

    // ---------------------------------------------------------------- istem
    void IstemKur()
    {
        var hud = GameObject.Find("GeriBildirimDuyuru");
        if (hud == null) return;
        istem = new GameObject("OnarimIstemi", typeof(RectTransform)).GetComponent<RectTransform>();
        istem.gameObject.layer = hud.layer;
        istem.SetParent(hud.transform, false);
        istem.anchorMin = istem.anchorMax = new Vector2(0.5f, 0.5f);
        istem.pivot = new Vector2(0.5f, 0.5f);
        istem.anchoredPosition = new Vector2(0f, -150f);
        istem.sizeDelta = new Vector2(480f, 50f);
        istemGrup = istem.gameObject.AddComponent<CanvasGroup>();
        istemGrup.alpha = 0f;
        istemGrup.blocksRaycasts = false;
        istemGrup.interactable = false;
        var z = istem.gameObject.AddComponent<Image>();
        z.color = new Color(0f, 0f, 0f, 0.55f);
        z.raycastTarget = false;

        TMP_FontAsset font = gm != null && gm.EnemyCounter != null ? gm.EnemyCounter.font : TMP_Settings.defaultFontAsset;
        var yrt = new GameObject("Yazi", typeof(RectTransform)).GetComponent<RectTransform>();
        yrt.gameObject.layer = istem.gameObject.layer;
        yrt.SetParent(istem, false);
        yrt.anchorMin = Vector2.zero; yrt.anchorMax = Vector2.one;
        yrt.offsetMin = new Vector2(12f, 8f); yrt.offsetMax = new Vector2(-12f, -4f);
        istemYazi = yrt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) istemYazi.font = font;
        istemYazi.fontSize = 22f;
        istemYazi.characterSpacing = 3f;
        istemYazi.alignment = TextAlignmentOptions.Center;
        istemYazi.enableWordWrapping = false;
        istemYazi.raycastTarget = false;
        istemYazi.color = new Color(0.918f, 0.941f, 0.961f);
        istemYazi.outlineWidth = 0.18f;
        istemYazi.outlineColor = new Color32(0, 0, 0, 200);
        YaziSigdir.Sigdir(istemYazi, 0.6f);

        cizgi =new GameObject("Cizgi", typeof(RectTransform)).GetComponent<RectTransform>();
        cizgi.gameObject.layer = istem.gameObject.layer;
        cizgi.SetParent(istem, false);
        cizgi.anchorMin = new Vector2(0f, 0f); cizgi.anchorMax = new Vector2(1f, 0f); cizgi.pivot = new Vector2(0.5f, 0f);
        cizgi.offsetMin = new Vector2(10f, 3f); cizgi.offsetMax = new Vector2(-10f, 6f);
        var cz = cizgi.gameObject.AddComponent<Image>();
        cz.color = new Color(1f, 1f, 1f, 0.14f);
        cz.raycastTarget = false;
        dolgu = new GameObject("Dolgu", typeof(RectTransform)).GetComponent<RectTransform>();
        dolgu.gameObject.layer = istem.gameObject.layer;
        dolgu.SetParent(cizgi, false);
        dolgu.anchorMin = Vector2.zero; dolgu.anchorMax = new Vector2(0f, 1f); dolgu.pivot = new Vector2(0f, 0.5f);
        dolgu.offsetMin = dolgu.offsetMax = Vector2.zero;
        dolguResim = dolgu.gameObject.AddComponent<Image>();
        dolguResim.color = new Color(1f, 0.69f, 0.12f);
        dolguResim.raycastTarget = false;
    }

    void IstemGuncelle(bool goster, bool olur, bool saglam, float soguma, bool kitVar)
    {
        if (istem == null) return;
        float dt = Time.unscaledDeltaTime;
        bool gizli = GameManager.isGamePaused;
        istemAlfa = Mathf.MoveTowards(istemAlfa, goster && !gizli ? 1f : 0f, dt * 6f);
        istemGrup.alpha = istemAlfa;
        if (istemAlfa <= 0f) { istemGenislik = 480f; istemTur = -1; return; }
        SavunmaNoktasi n = hedef != null ? hedef : aday;
        string ad = Dil.T(n != null ? n.ad : "JENERATÖR");
        string m;
        float ilerleme = 0f;
        // istemin türü değişince (onarıyor -> SAĞLAM) kutu yeniden ölçülür: kısa yazı geniş kutuda kalmasın
        int tur = durum == Durum.Onariyor ? 0 : saglam ? 1 : !kitVar ? 2 : soguma > 0f ? 3 : !olur ? 4 : 5;
        if (tur != istemTur) { istemTur = tur; istemGenislik = 480f; istemYazi.text = ""; }
        if (durum == Durum.Onariyor)
        {
            m = Dil.F("<color=#FFAF1F><b>ONARILIYOR</b></color>   {0}   <color=#7FD99A>+%{1}</color>   <size=80%>{2}  ·  {3} basılı tut</size>",
                      ad, KazancYuzde(oturumOnarilan), CanMetni(n, false), Tuslar.Ad(Tuslar.Eylem.Etkilesim));
            ilerleme = Mathf.Clamp01(oturumOnarilan / Mathf.Max(0.01f, oturumSinir));
        }
        else if (saglam) m = "<color=#8E9BA9>" + ad + "  ·  " + Dil.T("SAĞLAM") + "</color>";
        else if (!kitVar) m = Dil.F("<color=#FF5A4D>ONARIM KİTİ YOK</color>   <color=#8E9BA9>{0}  ·  {1}  ·  <size=80%>kutulardan topla</size></color>", ad, CanMetni(n, true));
        else if (soguma > 0f) m = Dil.F("<color=#8E9BA9>{0}  ·  {1}  ·  SOĞUYOR  {2} sn</color>", ad, CanMetni(n, true), Mathf.CeilToInt(soguma));
        else if (!olur) m = "<color=#8E9BA9>" + ad + "  ·  " + CanMetni(n, true) + "</color>";
        else m = Dil.F("<color=#FFAF1F><b>{0}</b></color>  basılı tut   ·   {1} ONAR   <size=80%>{2}  ·  <color=#7FD99A>en çok +%{3}</color>  ·  1 kit ({4})</size>",
                       Tuslar.Ad(Tuslar.Eylem.Etkilesim), ad, CanMetni(n, false), KazancYuzde(Zorluk.Simdiki.onarimMiktari), gm.OnarimKiti);
        if (istemYazi.text != m)
        {
            istemYazi.text = m;
            // uzun istem 480'lik kutudan taşıyordu: kutu yazıyla genişler (görünürken daralmaz, titremesin), sınırı aşarsa yazı küçülür
            istemGenislik = Mathf.Max(istemGenislik, Mathf.Min(IstemEnFazla, istemYazi.GetPreferredValues(m).x + 40f));
            istem.sizeDelta = new Vector2(istemGenislik, 50f);
        }
        dolgu.anchorMax = new Vector2(ilerleme, 1f);
        cizgi.gameObject.SetActive(durum == Durum.Onariyor);
    }

    // istemdeki ve mesajdaki yüzdeler HUD'daki jeneratör satırıyla aynı ölçekte: jeneratörün kendi canı (çubuk payı değil)
    static int KazancYuzde(float cubukPayi) => Mathf.Min(100, Mathf.RoundToInt(SavunmaNoktasi.KendiOlcek(cubukPayi) * 100f));

    // kendi canı sıfırın altına inmiş jeneratörde satır hemen oynamaz: çalışmasına ne kadar onarım kaldığını yazar
    static string CanMetni(SavunmaNoktasi n, bool buyuk)
    {
        if (n == null) return Dil.F(buyuk ? "CAN %{0}" : "can %{0}", 100);
        float acik = SavunmaNoktasi.KendiOlcek(n.Hasar) - 1f;
        if (acik > 0.005f) return Dil.F(buyuk ? "ÇÖKTÜ  ·  %{0} ONARINCA ÇALIŞIR" : "çöktü  ·  %{0} onarınca çalışır", Mathf.Max(1, Mathf.RoundToInt(acik * 100f)));
        return Dil.F(buyuk ? "CAN %{0}" : "can %{0}", Mathf.CeilToInt(n.KendiCan * 100f));
    }

    static void SesleriBul()
    {
        if (seslerArandi) return;
        seslerArandi = true;
        var l = new List<AudioClip>();
        for (int i = 1; i <= 3; i++) { var k = Resources.Load<AudioClip>("Elektrik/onarim_anahtar_" + i); if (k != null) l.Add(k); }
        anahtarSesleri = l.ToArray();
        tamamSesi = Resources.Load<AudioClip>("Elektrik/onarim_tamam");
    }

    // test: istemsiz başlat, E basılı sayılır
    public bool TestBaslat()
    {
        var sn = AdayBul(out panelNoktasi);
        if (sn == null || durum != Durum.Bos || Soguma(sn) > 0f || sn.Hasar <= 0.005f || gm.OnarimKiti <= 0) return false;
        Baslat(sn);
        testBasili = true;
        return true;
    }

    bool testBasili;
    public float TestZaman => t;
    public float OturumOnarilan => oturumOnarilan;
    public float TestKolZamani => kolZamani;
    public bool Onariyor => durum == Durum.Onariyor;
}
